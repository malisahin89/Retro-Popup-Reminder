namespace RetroPopup.Models;

/// <summary>
/// Hatırlatıcı zamanlama kurallarını hesaplayan saf yardımcılar.
/// Tüm zamanlar yerel saattir.
/// </summary>
public static class ReminderSchedule
{
    private const long MaxSteps = 20000;

    /// <summary>Erteleme süreleri için üst sınır: 366 gün (saniye).</summary>
    public const int MaxDelaySeconds = 366 * 24 * 60 * 60;

    public static bool TryParseTimeOfDay(string? text, out TimeSpan value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var parts = text.Trim().Split(':');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out int hours) || !int.TryParse(parts[1], out int minutes)) return false;
        if (hours < 0 || hours > 23 || minutes < 0 || minutes > 59) return false;

        value = new TimeSpan(hours, minutes, 0);
        return true;
    }

    public static string FormatTime(TimeSpan time) => $"{time.Hours:00}:{time.Minutes:00}";

    /// <summary>Saniye ve milisaniyeleri atarak dakika başına yuvarlar.</summary>
    public static DateTime TruncateToMinute(DateTime value) =>
        new(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);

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
    /// </summary>
    public static DateTime? GetNextTrigger(Reminder reminder, DateTime now)
    {
        if (reminder.SnoozeUntil.HasValue) return reminder.SnoozeUntil;

        return reminder.Kind switch
        {
            ScheduleKind.OneTime => reminder.Completed ? null : reminder.OneTimeAt,
            ScheduleKind.Daily => GetDailyTrigger(reminder, now),
            ScheduleKind.Interval => GetIntervalTrigger(reminder, now),
            _ => null,
        };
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
        int interval = Math.Max(1, reminder.IntervalMinutes);
        DateTime anchor = TruncateToMinute(reminder.Anchor ?? reminder.LastTriggeredAt ?? now);
        long stepTicks = (long)interval * TimeSpan.TicksPerMinute;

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

        // 1) Geçmişte kalan en son uygun tetikleme (kaçırılmış olabilir).
        if (now >= anchor)
        {
            long kNow = (now.Ticks - anchor.Ticks) / stepTicks;
            for (long k = kNow; k >= 1 && k > kNow - MaxSteps; k--)
            {
                DateTime candidate = anchor.AddTicks(k * stepTicks);
                if (useWindow && !InWindow(candidate.TimeOfDay, windowFrom, windowTo)) continue;

                if (!reminder.LastTriggeredAt.HasValue || candidate > reminder.LastTriggeredAt.Value)
                    return candidate;

                break;
            }
        }

        // 2) Gelecekteki ilk uygun tetikleme.
        long kStart = now >= anchor ? (now.Ticks - anchor.Ticks) / stepTicks + 1 : 1;
        if (kStart < 1) kStart = 1;

        for (long k = kStart; k < kStart + MaxSteps; k++)
        {
            DateTime candidate = anchor.AddTicks(k * stepTicks);
            if (candidate <= now) continue;
            if (useWindow && !InWindow(candidate.TimeOfDay, windowFrom, windowTo)) continue;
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
