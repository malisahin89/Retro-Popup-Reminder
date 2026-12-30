using RetroPopup.Properties;

namespace RetroPopup.Models;

public static class DurationFormat
{
    public static string FormatDuration(int seconds)
    {
        seconds = Math.Max(0, seconds);
        if (seconds > 0 && seconds % 86400 == 0)
            return Strings.Get("Duration_Day", seconds / 86400);
        if (seconds > 0 && seconds % 3600 == 0)
            return Strings.Get("Duration_Hour", seconds / 3600);
        if (seconds > 0 && seconds % 60 == 0)
            return Strings.Get("Duration_Minute", seconds / 60);
        return Strings.Get("Duration_Second", seconds);
    }
}
