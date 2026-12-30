using Microsoft.Win32;

using RetroPopup.Models;

namespace RetroPopup.Services;

/// <summary>
/// UI thread üzerinde çalışan zamanlayıcı. Sıradaki tetiklemeye kalan süre kadar uyur
/// (en fazla 30 sn), böylece uyku/geri yükleme ve saat değişiklikleri de yakalanır.
/// Vadesi geçmiş (kaçırılmış) tetiklemeler de bir kez gösterilmek üzere kuyruğa verilir.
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
    public event Action<Reminder>? ReminderDue;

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

    private void CheckNow()
    {
        if (_disposed) return;

        _timer.Stop();
        var now = DateTime.Now;
        var store = _getStore();

        if (!store.Paused && _notBefore <= now)
        {
            // Olay işleyicileri listeyi değiştirebileceği için anlık kopya üzerinde dönülür.
            foreach (var reminder in store.Reminders.ToArray())
            {
                if (_disposed) return;
                if (!reminder.Enabled) continue;

                var trigger = ReminderSchedule.GetNextTrigger(reminder, now);
                if (!trigger.HasValue || trigger.Value > now) continue;

                if (reminder.SnoozeUntil.HasValue && reminder.SnoozeUntil.Value <= now)
                {
                    reminder.SnoozeUntil = null;
                }
                else
                {
                    // Yeni tetikleme turu: erteleme sayacı sıfırlanır.
                    reminder.SnoozeCount = 0;
                    reminder.TriggerCount = Math.Max(0, reminder.TriggerCount) + 1;
                }

                if (reminder.Kind == ScheduleKind.OneTime)
                    reminder.Completed = true;

                reminder.LastTriggeredAt = now;

                try { _save(); } catch { /* kayıt hatası gösterimi engellemesin */ }

                try { ReminderDue?.Invoke(reminder); } catch { }
            }
        }

        Reschedule();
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
