using RetroPopup.Models;
using RetroPopup.Properties;

namespace RetroPopup.Services;

public sealed class SnoozePlan
{
    public List<PopupSnoozeItem> Buttons { get; init; } = new();
    public int MaxCount { get; init; }
    public bool UseGlobal { get; init; } = true;
    public bool MaxReached { get; init; }
}

/// <summary>Genel ve hatırlatıcıya özel erteleme ayarlarını tek noktada çözer.</summary>
public static class SnoozeService
{
    public static string FormatLabel(int seconds, string? customLabel = null)
    {
        if (!string.IsNullOrWhiteSpace(customLabel)) return customLabel.Trim();
        seconds = Math.Max(0, seconds);
        if (seconds > 0 && seconds % 3600 == 0)
            return Strings.Get("SnoozeHour", seconds / 3600);
        if (seconds > 0 && seconds % 60 == 0)
            return Strings.Get("SnoozeMinute", seconds / 60);
        return Strings.Get("SnoozeSecond", seconds);
    }

    public static SnoozePlan Resolve(ReminderStore? store, Reminder? reminder)
    {
        store ??= new ReminderStore();
        var custom = reminder?.Snooze;
        if (custom == null || custom.UseGlobal)
        {
            var buttons = new List<PopupSnoozeItem>();
            int firstMinutes = store.SnoozeMinutes > 0 ? store.SnoozeMinutes : 0;
            int secondMinutes = store.SnoozeMinutesSecondary;
            if (firstMinutes > 0)
            {
                buttons.Add(new PopupSnoozeItem
                {
                    Seconds = firstMinutes * 60,
                    Label = FormatLabel(firstMinutes * 60),
                });
                if (secondMinutes > 0 && secondMinutes != firstMinutes)
                {
                    buttons.Add(new PopupSnoozeItem
                    {
                        Seconds = secondMinutes * 60,
                        Label = FormatLabel(secondMinutes * 60),
                    });
                }
            }
            return new SnoozePlan { Buttons = buttons, MaxCount = 0, UseGlobal = true };
        }

        int maxCount = Math.Max(0, custom.MaxCount);
        int snoozeCount = Math.Max(0, reminder?.SnoozeCount ?? 0);
        if (maxCount > 0 && snoozeCount >= maxCount)
            return new SnoozePlan { Buttons = new List<PopupSnoozeItem>(), MaxCount = maxCount, UseGlobal = false, MaxReached = true };

        int count = Math.Clamp(custom.ButtonCount, 0, 2);
        int first = custom.DurationSeconds;
        int second = custom.Duration2Seconds;
        if (first <= 0) count = 0;
        if (count >= 2 && second <= 0) count = 1;

        var result = new List<PopupSnoozeItem>();
        if (count >= 1)
        {
            result.Add(new PopupSnoozeItem { Seconds = first, Label = FormatLabel(first, custom.Label) });
            if (count >= 2)
                result.Add(new PopupSnoozeItem { Seconds = second, Label = FormatLabel(second, custom.Label2) });
        }
        return new SnoozePlan { Buttons = result, MaxCount = maxCount, UseGlobal = false };
    }
}
