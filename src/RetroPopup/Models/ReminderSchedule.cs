namespace RetroPopup.Models;

/// <summary>
/// Hatırlatıcı zamanlama kurallarını hesaplayan saf yardımcılar.
/// Tüm zamanlar yerel saattir.
/// </summary>
public static class ReminderSchedule
{
    private const long MaxSteps = 20000;

    /// <summary>Aralıklı hatırlatıcı için üst sınır: 7 gün (saniye).</summary>
    public const int MaxIntervalSeconds = 7 * 24 * 60 * 60;

    /// <summary>Gecikme için üst sınır: 366 gün (saniye).</summary>
    public const int MaxDelaySeconds = 366 * 24 * 60 * 60;

    /// <summary>
    /// "HH:mm" ve "HH:mm:ss" biçimlerini kabul eder.
    /// </summary>
    public static bool TryParseTimeOfDay(string? text, out TimeSpan value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var parts = text.Trim().Split(':');
        if (parts.Length != 2 && parts.Length != 3) return false;
        if (!int.TryParse(parts[0].Trim(), out int hours) ||
            !int.TryParse(parts[1].Trim(), out int minutes)) return false;
        int seconds = 0;
        if (parts.Length == 3 && !int.TryParse(parts[2].Trim(), out seconds)) return false;
        if (hours < 0 || hours > 23 || minutes < 0 || minutes > 59 || seconds < 0 || seconds > 59) return false;

        value = new TimeSpan(hours, minutes, seconds);
        return true;
    }

    /// <summary>Saniye sıfırsa eski biçimde (HH:mm), değilse HH:mm:ss olarak biçimler.</summary>
    public static string FormatTime(TimeSpan time) =>
        time.Seconds == 0
            ? $"{time.Hours:00}:{time.Minutes:00}"
            : $"{time.Hours:00}:{time.Minutes:00}:{time.Seconds:00}";

    /// <summary>Saniye ve milisaniyeleri atarak dakika başına yuvarlar.</summary>
    public static DateTime TruncateToMinute(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);

    /// <summary>Milisaniyeleri atarak saniye başına yuvarlar.</summary>
    public static DateTime TruncateToSecond(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, value.Second, value.Kind);

    /// <summary>
    /// Aralıklı hatırlatıcının çapasını hizalar. Tam dakika aralıklarında eski
    /// davranış (dakika başı) korunur; saniye hassasiyetli aralıklarda saniye korunur.
    /// </summary>
    public static DateTime AlignAnchor(DateTime anchor, int intervalSeconds) =>
        intervalSeconds >= 60 && intervalSeconds % 60 == 0
            ? TruncateToMinute(anchor)
            : TruncateToSecond(anchor);

    public static int GetIntervalSeconds(Reminder reminder)
    {
        int seconds = reminder.IntervalSeconds > 0
            ? reminder.IntervalSeconds
            : Math.Max(1, reminder.IntervalMinutes) * 60;
        return Math.Clamp(seconds, 1, MaxIntervalSeconds);
    }

    /// <summary>Zamanlama kuralının özeti; iki kaydın aynı kurala sahip olup olmadığını karşılaştırmak için.</summary>
    public static string Signature(Reminder reminder) => reminder.Kind switch
    {
        ScheduleKind.OneTime => $"O|{reminder.OneTimeAt:yyyyMMddHHmmss}",
        ScheduleKind.Daily => $"D|{string.Join(",", GetTimes(reminder).Select(FormatTime))}|{string.Join(",", GetDays(reminder).OrderBy(d => (int)d))}",
        ScheduleKind.Interval => $"I|{GetIntervalSeconds(reminder)}|{reminder.UseActiveHours}|{(reminder.UseActiveHours ? reminder.ActiveFrom + "-" + reminder.ActiveTo : string.Empty)}",
        _ => $"C|{string.Join(",", (reminder.Sources ?? new List<Guid>()).Distinct().OrderBy(s => s))}|{reminder.SourceRule}|{reminder.DelaySeconds}|{reminder.CountFrom}|{reminder.CountAutoDismiss}",
    };

    public static List<TimeSpan> GetTimes(Reminder reminder)
    {
        var result = new List<TimeSpan>();
        if (reminder.Times == null) return result;

        foreach (var text in reminder.Times)
        {
            if (TryParseTimeOfDay(text, out var time) && !result.Contains(time))
                result.Add(time);
        }
        result.Sort();
        return result;
    }

    public static HashSet<DayOfWeek> GetDays(Reminder reminder)
    {
        if (reminder.Days == null || reminder.Days.Count == 0)
            return new HashSet<DayOfWeek>(Enum.GetValues<DayOfWeek>());

        return new HashSet<DayOfWeek>(reminder.Days);
    }

    /// <summary>
    /// Verilen ana göre sıradaki tetikleme zamanını döner.
    /// Dönüş değeri geçmişte olabilir: bu, kaçırılmış ve henüz gösterilmemiş bir tetikleme olduğunu belirtir.
    /// Chained hatırlatıcılarda sıradaki zaman bekleyen zincir tetiklemelerinin en erkenidir.
    /// </summary>
    public static DateTime? GetNextTrigger(Reminder reminder, DateTime now)
    {
        if (reminder.SnoozeUntil.HasValue) return reminder.SnoozeUntil;

        if (reminder.Kind == ScheduleKind.Chained)
            return GetEarliestPendingDue(reminder);

        return GetScheduledTrigger(reminder, now);
    }

    /// <summary>
    /// Erteleme ve zincir bekleyenlerini hesaba katmadan normal planlı tetikleme zamanı.
    /// Scheduler normal kural ile zincir bekleyenlerini ayrı ayrı işler.
    /// </summary>
    public static DateTime? GetScheduledTrigger(Reminder reminder, DateTime now)
    {
        return reminder.Kind switch
        {
            ScheduleKind.OneTime => reminder.Completed ? null : reminder.OneTimeAt,
            ScheduleKind.Daily => GetDailyTrigger(reminder, now),
            ScheduleKind.Interval => GetIntervalTrigger(reminder, now),
            _ => null,
        };
    }

    /// <summary>Vadesi gelmiş (veya geçmiş) bekleyen zincir tetiklemelerini sıralı döner.</summary>
    public static List<PendingTrigger> GetPendingTriggersDue(Reminder reminder, DateTime now)
    {
        var result = new List<PendingTrigger>();
        if (reminder.PendingTriggers == null || reminder.PendingTriggers.Count == 0)
            return result;

        foreach (var pending in reminder.PendingTriggers)
        {
            if (pending.DueAt <= now) result.Add(pending);
        }

        result.Sort((a, b) =>
        {
            int byDue = a.DueAt.CompareTo(b.DueAt);
            if (byDue != 0) return byDue;
            int byCreated = a.CreatedAt.CompareTo(b.CreatedAt);
            if (byCreated != 0) return byCreated;
            return a.Id.CompareTo(b.Id);
        });
        return result;
    }

    public static DateTime? GetEarliestPendingDue(Reminder reminder)
    {
        if (reminder.PendingTriggers == null || reminder.PendingTriggers.Count == 0)
            return null;

        DateTime? earliest = null;
        foreach (var pending in reminder.PendingTriggers)
        {
            if (!earliest.HasValue || pending.DueAt < earliest.Value)
                earliest = pending.DueAt;
        }
        return earliest;
    }

    private static DateTime? GetDailyTrigger(Reminder reminder, DateTime now)
    {
        var times = GetTimes(reminder);
        if (times.Count == 0) return null;

        var days = GetDays(reminder);

        // 1) Geçmişte kalan en son tetikleme zamanı (kaçırılmış olabilir).
        DateTime? latest = null;
        for (int dayOffset = 0; dayOffset <= 7 && !latest.HasValue; dayOffset++)
        {
            DateTime date = now.Date.AddDays(-dayOffset);
            if (!days.Contains(date.DayOfWeek)) continue;

            for (int i = times.Count - 1; i >= 0; i--)
            {
                DateTime candidate = date + times[i];
                if (candidate <= now)
                {
                    latest = candidate;
                    break;
                }
            }
        }

        if (latest.HasValue && (!reminder.LastTriggeredAt.HasValue || latest.Value > reminder.LastTriggeredAt.Value))
            return latest;

        // 2) Gelecekteki ilk tetikleme.
        for (int dayOffset = 0; dayOffset <= 8; dayOffset++)
        {
            DateTime date = now.Date.AddDays(dayOffset);
            if (!days.Contains(date.DayOfWeek)) continue;

            foreach (var time in times)
            {
                DateTime candidate = date + time;
                if (candidate > now) return candidate;
            }
        }
        return null;
    }

    private static DateTime? GetIntervalTrigger(Reminder reminder, DateTime now)
    {
        int interval = GetIntervalSeconds(reminder);
        DateTime anchor = AlignAnchor(reminder.Anchor ?? reminder.LastTriggeredAt ?? now, interval);
        long stepTicks = (long)interval * TimeSpan.TicksPerSecond;

        bool useWindow = false;
        TimeSpan windowFrom = default, windowTo = default;
        if (reminder.UseActiveHours
            && TryParseTimeOfDay(reminder.ActiveFrom, out var from)
            && TryParseTimeOfDay(reminder.ActiveTo, out var to)
            && from != to)
        {
            useWindow = true;
            windowFrom = from;
            windowTo = to;
        }

        // Saniye aralıklarında aktif saat penceresi günlerce uzakta olabileceğinden
        // adım sınırını aralığa göre genişlet (en fazla 2 günlük kapsama, üst sınırla).
        long maxSteps = Math.Max(MaxSteps, TimeSpan.TicksPerDay * 2 / stepTicks + 10);
        maxSteps = Math.Min(maxSteps, 2_000_000);

        // 1) Geçmişte kalan en son uygun tetikleme (kaçırılmış olabilir).
        if (now >= anchor)
        {
            long kNow = (now.Ticks - anchor.Ticks) / stepTicks;
            for (long k = kNow; k >= 1 && k > kNow - maxSteps; k--)
            {
                DateTime candidate = anchor.AddTicks(k * stepTicks);
                if (useWindow && !InWindow(candidate.TimeOfDay, windowFrom, windowTo))
                {
                    // Pencere dışındaysa adım adım gezmek yerine önceki pencerenin bitişine atla.
                    DateTime end = candidate.Date + windowTo;
                    if (end > candidate) end = end.AddDays(-1);
                    long jump = (end.Ticks - anchor.Ticks + stepTicks - 1) / stepTicks - 1;
                    if (jump < k - 1) k = jump + 1;
                    continue;
                }

                if (!reminder.LastTriggeredAt.HasValue || candidate > reminder.LastTriggeredAt.Value)
                    return candidate;

                break;
            }
        }

        // 2) Gelecekteki ilk uygun tetikleme.
        long kStart = now >= anchor ? (now.Ticks - anchor.Ticks) / stepTicks + 1 : 1;
        if (kStart < 1) kStart = 1;

        for (long k = kStart; k < kStart + maxSteps; k++)
        {
            DateTime candidate = anchor.AddTicks(k * stepTicks);
            if (candidate <= now) continue;
            if (useWindow && !InWindow(candidate.TimeOfDay, windowFrom, windowTo))
            {
                // Bir sonraki pencere başlangıcına doğrudan atla.
                DateTime start = candidate.Date + windowFrom;
                if (start <= candidate) start = start.AddDays(1);
                long jump = (start.Ticks - anchor.Ticks + stepTicks - 1) / stepTicks;
                if (jump > k + 1) k = jump - 1;
                continue;
            }
            return candidate;
        }
        return null;
    }

    private static bool InWindow(TimeSpan timeOfDay, TimeSpan from, TimeSpan to)
    {
        if (from < to) return timeOfDay >= from && timeOfDay < to;
        // Gece yarısını aşan aralık (ör. 22:00 - 06:00)
        return timeOfDay >= from || timeOfDay < to;
    }
}
