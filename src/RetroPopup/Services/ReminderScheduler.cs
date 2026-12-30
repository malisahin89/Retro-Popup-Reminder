using Microsoft.Win32;

using RetroPopup.Models;

namespace RetroPopup.Services;

/// <summary>Scheduler'ın UI thread'ine ilettiği tetikleme bilgisi.</summary>
public sealed class ReminderDueEventArgs : EventArgs
{
    public ReminderDueEventArgs(Reminder reminder, bool snoozeReopened, bool fromChainPending, PendingTrigger? pendingTrigger,
        DateTime? previousTriggeredAt = null)
    {
        Reminder = reminder;
        SnoozeReopened = snoozeReopened;
        FromChainPending = fromChainPending;
        PendingTrigger = pendingTrigger;
        PreviousTriggeredAt = previousTriggeredAt;
    }

    public Reminder Reminder { get; }
    public bool SnoozeReopened { get; }
    public bool FromChainPending { get; }
    public PendingTrigger? PendingTrigger { get; }

    /// <summary>LastTriggeredAt'in bu tetiklemeyle üzerine yazılmadan önceki değeri.</summary>
    public DateTime? PreviousTriggeredAt { get; }
}

/// <summary>
/// UI thread üzerinde çalışan zamanlayıcı. Sıradaki tetiklemeye kalan süre kadar uyur
/// (en fazla 30 sn), böylece uyku/geri yükleme ve saat değişiklikleri de yakalanır.
/// Vadesi geçmiş (kaçırılmış) tetiklemeler de gösterilmek üzere kuyruğa verilir.
/// </summary>
public sealed class ReminderScheduler : IDisposable
{
    private const int MaxSleepMs = 30000;
    private const int MinSleepMs = 50;

    private readonly Func<ReminderStore> _getStore;
    private readonly Action _save;
    private readonly Action<Action> _postToUi;
    private readonly System.Windows.Forms.Timer _timer = new();

    private DateTime _notBefore = DateTime.MinValue;
    private bool _disposed;

    /// <summary>Vadesi gelen hatırlatıcı; UI thread'inde tetiklenir.</summary>
    public event Action<ReminderDueEventArgs>? ReminderDue;

    public ReminderScheduler(Func<ReminderStore> getStore, Action save, Action<Action> postToUi)
    {
        _getStore = getStore;
        _save = save;
        _postToUi = postToUi;

        _timer.Tick += (_, _) => CheckNow();
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        SystemEvents.TimeChanged += OnTimeChanged;
    }

    public void Start() => Reschedule();

    public void Reschedule()
    {
        if (_disposed) return;

        _timer.Stop();
        var now = DateTime.Now;
        DateTime? next = null;

        var store = _getStore();
        if (!store.Paused)
        {
            foreach (var reminder in store.Reminders)
            {
                if (!reminder.Enabled) continue;
                var trigger = ReminderSchedule.GetNextTrigger(reminder, now);
                if (trigger.HasValue && (!next.HasValue || trigger.Value < next.Value))
                    next = trigger.Value;
            }
        }

        double delayMs;
        if (store.Paused || !next.HasValue)
        {
            delayMs = MaxSleepMs;
        }
        else if (next.Value <= now)
        {
            // Vadesi gelmiş/geçmiş: hemen kontrol et (uyandıktan hemen sonra değilse).
            delayMs = _notBefore > now ? (_notBefore - now).TotalMilliseconds : MinSleepMs;
        }
        else
        {
            delayMs = (next.Value - now).TotalMilliseconds;
        }

        delayMs = Math.Clamp(delayMs, MinSleepMs, MaxSleepMs);
        _timer.Interval = (int)Math.Ceiling(delayMs);
        _timer.Start();
    }

    /// <summary>Duraklatmadan çıkınca veya ayarlar değişince bekleme penceresini sıfırlar.</summary>
    public void OnResumedFromPause()
    {
        _notBefore = DateTime.MinValue;
        Reschedule();
    }

    private sealed class DueEvent
    {
        public DateTime SortDue;
        public int ReminderOrder;
        public Reminder Reminder = null!;
        public bool SnoozeReopened;
        public bool FromChainPending;
        public PendingTrigger? Pending;
        public DateTime? PreviousTriggeredAt;
    }

    private void CheckNow()
    {
        if (_disposed) return;

        _timer.Stop();
        var now = DateTime.Now;
        var store = _getStore();
        var events = new List<DueEvent>();
        bool stateChanged = false;

        if (!store.Paused && _notBefore <= now)
        {
            int reminderOrder = 0;
            // Olay işleyicileri listeyi değiştirebileceği için anlık kopya üzerinde dönülür.
            foreach (var reminder in store.Reminders.ToArray())
            {
                if (_disposed) return;
                int order = reminderOrder++;
                if (!reminder.Enabled) continue;

                // Erteleme aktifse yalnızca erteleme bitişi işlenir.
                if (reminder.SnoozeUntil.HasValue)
                {
                    DateTime snoozeAt = reminder.SnoozeUntil.Value;
                    if (snoozeAt <= now)
                    {
                        DateTime? previousAt = reminder.LastTriggeredAt;
                        reminder.SnoozeUntil = null;
                        reminder.LastTriggeredAt = now;
                        stateChanged = true;
                        events.Add(new DueEvent
                        {
                            SortDue = snoozeAt,
                            ReminderOrder = order,
                            Reminder = reminder,
                            SnoozeReopened = true,
                            PreviousTriggeredAt = previousAt,
                        });
                    }
                    continue;
                }

                if (reminder.Kind == ScheduleKind.Chained)
                {
                    ProcessPendingTriggers(reminder, now, order, events, ref stateChanged);
                    continue;
                }

                var trigger = ReminderSchedule.GetScheduledTrigger(reminder, now);
                if (!trigger.HasValue || trigger.Value > now) continue;

                if (reminder.Kind == ScheduleKind.OneTime) reminder.Completed = true;
                DateTime? previousTriggeredAt = reminder.LastTriggeredAt;
                reminder.LastTriggeredAt = now;
                reminder.SnoozeCount = 0;
                reminder.TriggerCount = Math.Max(0, reminder.TriggerCount) + 1;
                stateChanged = true;

                events.Add(new DueEvent
                {
                    SortDue = trigger.Value,
                    ReminderOrder = order,
                    Reminder = reminder,
                    PreviousTriggeredAt = previousTriggeredAt,
                });
            }
        }

        if (stateChanged)
        {
            // Durum güncellemeleri tek kayıt noktasında toplanır.
            try { _save(); } catch { /* kayıt hatası gösterimi engellemesin */ }
        }

        if (events.Count > 0)
        {
            foreach (var due in events
                         .OrderBy(e => e.SortDue)
                         .ThenBy(e => e.ReminderOrder))
            {
                if (_disposed) return;
                try
                {
                    ReminderDue?.Invoke(new ReminderDueEventArgs(
                        due.Reminder, due.SnoozeReopened, due.FromChainPending, due.Pending,
                        due.PreviousTriggeredAt));
                }
                catch { }
            }
        }

        Reschedule();
    }

    private static void ProcessPendingTriggers(Reminder reminder, DateTime now, int reminderOrder,
        List<DueEvent> events, ref bool stateChanged)
    {
        var duePending = ReminderSchedule.GetPendingTriggersDue(reminder, now);
        if (duePending.Count == 0) return;

        // Birikmiş tetiklemeler aynı popup'ı art arda açmasın: hepsi tüketilir, yalnız sonuncusu gösterilir.
        foreach (var pending in duePending)
            reminder.PendingTriggers!.Remove(pending);

        var latest = duePending[^1];
        DateTime? previousTriggeredAt = reminder.LastTriggeredAt;
        reminder.LastTriggeredAt = now;
        reminder.SnoozeCount = 0;
        reminder.TriggerCount = Math.Max(0, reminder.TriggerCount) + 1;
        stateChanged = true;

        events.Add(new DueEvent
        {
            SortDue = latest.DueAt,
            ReminderOrder = reminderOrder,
            Reminder = reminder,
            FromChainPending = true,
            Pending = latest,
            PreviousTriggeredAt = previousTriggeredAt,
        });
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (_disposed) return;
        if (e.Mode != PowerModes.Resume) return;

        // Sistem uyandıktan hemen sonra popup fırlatmamak için kısa bir bekleme.
        _notBefore = DateTime.Now.AddSeconds(2);
        _postToUi(Reschedule);
    }

    private void OnTimeChanged(object? sender, EventArgs e)
    {
        if (_disposed) return;
        _postToUi(Reschedule);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        SystemEvents.TimeChanged -= OnTimeChanged;
        _timer.Stop();
        _timer.Dispose();
    }
}
