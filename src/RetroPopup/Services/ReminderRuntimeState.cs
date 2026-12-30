using RetroPopup.Models;

namespace RetroPopup.Services;

/// <summary>
/// Hatırlatıcının çalışma durumunu (tanımından bağımsız alanlar) kopyalayan ve sıfırlayan
/// ortak kurallar. Düzenleyici, toplu işlemler, içe aktarma ve tepsi aynı kuralları kullanır.
/// </summary>
public static class ReminderRuntimeState
{
    /// <summary>
    /// Canlı depodaki çalışma durumunu ayarlar penceresinin kopyasına Id ile aktarır.
    /// Kopyada zamanlaması veya etkinliği değişmiş (henüz uygulanamamış) kayıtlara dokunulmaz.
    /// </summary>
    public static void CopyMatching(ReminderStore from, ReminderStore to)
    {
        if (ReferenceEquals(from, to)) return;

        var targets = new Dictionary<Guid, Reminder>();
        foreach (var reminder in to.Reminders) targets[reminder.Id] = reminder;

        foreach (var source in from.Reminders)
        {
            if (!targets.TryGetValue(source.Id, out var target)) continue;
            if (source.Enabled != target.Enabled) continue;
            if (ReminderSchedule.Signature(source) != ReminderSchedule.Signature(target)) continue;
            Copy(source, target);
        }
    }

    public static void Copy(Reminder from, Reminder to)
    {
        to.LastTriggeredAt = from.LastTriggeredAt;
        to.Completed = from.Completed;
        to.SnoozeUntil = from.SnoozeUntil;
        to.SnoozeCount = from.SnoozeCount;
        to.TriggerCount = from.TriggerCount;
        to.PendingTriggers = (from.PendingTriggers ?? new List<PendingTrigger>())
            .Select(p => new PendingTrigger
            {
                Id = p.Id,
                DueAt = p.DueAt,
                SourceId = p.SourceId,
                Reason = p.Reason,
                CreatedAt = p.CreatedAt,
            })
            .ToList();
        to.SatisfiedSources = new Dictionary<Guid, DateTime>(from.SatisfiedSources ?? new Dictionary<Guid, DateTime>());
    }

    /// <summary>Pasifken kaçırılan tetiklemeler, yeniden etkinleştirince hemen açılmasın.</summary>
    public static void ResetForReenable(Reminder reminder, DateTime now)
    {
        reminder.LastTriggeredAt = now;
        DropOverdue(reminder, now);
    }

    /// <summary>Zamanlama değişti: eski kurala ait durum yeni kurala taşınmaz.</summary>
    public static void ResetForScheduleChange(Reminder reminder, DateTime now)
    {
        reminder.LastTriggeredAt = now;
        reminder.SnoozeUntil = null;
        reminder.Completed = false;
        if (reminder.Kind == ScheduleKind.Interval)
            reminder.Anchor = ReminderSchedule.AlignAnchor(now, ReminderSchedule.GetIntervalSeconds(reminder));
        reminder.PendingTriggers = new List<PendingTrigger>();
        reminder.SatisfiedSources = new Dictionary<Guid, DateTime>();
    }

    /// <summary>
    /// Dosyadan gelen kaydı bugüne uyarlar: dosyanın yazıldığı andan beri geçen
    /// tetiklemeler kaçırılmış sayılıp içe aktarınca art arda açılmaz.
    /// </summary>
    public static void PrepareImported(Reminder reminder, DateTime now)
    {
        if (reminder.Kind is ScheduleKind.Daily or ScheduleKind.Interval)
            reminder.LastTriggeredAt = now;
        DropOverdue(reminder, now);
        CompletePastOneTime(reminder, now);
    }

    public static void CompletePastOneTime(Reminder reminder, DateTime now)
    {
        if (reminder.Kind == ScheduleKind.OneTime && reminder.OneTimeAt <= now)
            reminder.Completed = true;
    }

    private static void DropOverdue(Reminder reminder, DateTime now)
    {
        if (reminder.SnoozeUntil <= now) reminder.SnoozeUntil = null;
        reminder.PendingTriggers?.RemoveAll(p => p == null || p.DueAt <= now);
    }
}
