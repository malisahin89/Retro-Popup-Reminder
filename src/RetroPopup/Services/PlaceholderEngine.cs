using System.Globalization;
using RetroPopup.Models;
using RetroPopup.Properties;

namespace RetroPopup.Services;

/// <summary>Dinamik yer tutucuların çözümünde kullanılan bağlam.</summary>
public sealed class PlaceholderContext
{
    public DateTime Now { get; set; } = DateTime.Now;
    public DateTime? TargetTime { get; set; }
    public DateTime? LastTriggeredAt { get; set; }
    public int TriggerCount { get; set; }
    public int SnoozeCount { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();
    public CultureInfo? Culture { get; set; }
    public Random? Random { get; set; }

    /// <summary>Önizleme/test için örnek bağlam: rastgele seçimlerde ilk seçenek kullanılır.</summary>
    public bool Sample { get; set; }

    public static PlaceholderContext ForReminder(Reminder? reminder, IEnumerable<Tag>? tags = null,
        DateTime? now = null, bool sample = false)
    {
        var at = now ?? DateTime.Now;
        if (reminder == null)
            return new PlaceholderContext { Now = at, Sample = sample };

        DateTime? target = reminder.SnoozeUntil
            ?? (reminder.Kind == ScheduleKind.OneTime
                ? reminder.OneTimeAt
                : ReminderSchedule.GetNextTrigger(reminder, at) ?? reminder.OneTimeAt);

        var names = new List<string>();
        if (tags != null && reminder.TagIds != null)
        {
            var byId = tags.Where(t => t != null).GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First());
            foreach (var id in reminder.TagIds)
            {
                if (byId.TryGetValue(id, out var tag) && !string.IsNullOrWhiteSpace(tag.Name))
                    names.Add(tag.Name.Trim());
            }
        }

        return new PlaceholderContext
        {
            Now = at,
            TargetTime = target,
            LastTriggeredAt = reminder.LastTriggeredAt,
            TriggerCount = reminder.TriggerCount,
            SnoozeCount = reminder.SnoozeCount,
            Title = reminder.Title ?? string.Empty,
            Name = reminder.Name ?? string.Empty,
            Tags = names,
            Sample = sample,
            Random = sample ? null : Random.Shared,
        };
    }
}

/// <summary>
/// {anahtar} ve {anahtar:argüman} biçimindeki yer tutucuları çözer.
/// {{ ve }} kaçışları düz metin olarak yazılır; bilinmeyen anahtarlar olduğu gibi bırakılır.
/// </summary>
public static class PlaceholderEngine
{
    private static readonly HashSet<string> KnownKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "date", "time", "datetime",
        "countdown", "elapsed",
        "triggerCount", "trigger_count", "triggers",
        "snoozeCount", "snooze_count", "snoozes",
        "title", "name", "tags",
        "random",
    };

    private static readonly string[] DateNamed = { "short", "long", "iso", "full" };
    private static readonly string[] TimeNamed = { "short", "seconds", "long", "iso" };
    private static readonly string[] DateTimeNamed = { "short", "long", "iso", "full" };

    public static IReadOnlyCollection<string> SupportedKeys => KnownKeys;

    public static string Resolve(string? template, PlaceholderContext? context)
    {
        if (string.IsNullOrEmpty(template)) return template ?? string.Empty;
        if (template.IndexOfAny(new[] { '{', '}' }) < 0) return template;
        context ??= new PlaceholderContext();

        var sb = new System.Text.StringBuilder(template.Length + 16);
        int i = 0;
        while (i < template.Length)
        {
            char c = template[i];
            if (c == '{')
            {
                if (i + 1 < template.Length && template[i + 1] == '{')
                {
                    sb.Append('{');
                    i += 2;
                    continue;
                }

                int close = template.IndexOf('}', i + 1);
                if (close < 0)
                {
                    sb.Append(template, i, template.Length - i);
                    break;
                }

                string inner = template.Substring(i + 1, close - i - 1);
                if (TryResolvePlaceholder(inner, context, out string? value))
                {
                    sb.Append(value);
                }
                else
                {
                    sb.Append('{').Append(inner).Append('}');
                }
                i = close + 1;
                continue;
            }

            if (c == '}')
            {
                if (i + 1 < template.Length && template[i + 1] == '}')
                {
                    sb.Append('}');
                    i += 2;
                    continue;
                }
                sb.Append('}');
                i++;
                continue;
            }

            sb.Append(c);
            i++;
        }
        return sb.ToString();
    }

    /// <summary>Şablondaki tanınmayan anahtarların listesini döndürür (düzenleyici uyarısı için).</summary>
    public static List<string> FindUnknownKeys(string? template)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(template)) return result;

        int i = 0;
        while (i < template.Length)
        {
            char c = template[i];
            if (c == '{')
            {
                if (i + 1 < template.Length && template[i + 1] == '{')
                {
                    i += 2;
                    continue;
                }
                int close = template.IndexOf('}', i + 1);
                if (close < 0) break;
                string inner = template.Substring(i + 1, close - i - 1);
                string key = SplitInner(inner).Key;
                if (key.Length > 0 && !KnownKeys.Contains(key))
                {
                    if (!result.Contains(key, StringComparer.OrdinalIgnoreCase)) result.Add(key);
                }
                i = close + 1;
                continue;
            }
            if (c == '}' && i + 1 < template.Length && template[i + 1] == '}')
                i += 2;
            else
                i++;
        }
        return result;
    }

    public static bool HasUnknownKeys(string? template) => FindUnknownKeys(template).Count > 0;

    private static (string Key, string? Arg) SplitInner(string inner)
    {
        int colon = inner.IndexOf(':');
        if (colon < 0)
        {
            string k = inner.Trim();
            return (k, null);
        }
        return (inner.Substring(0, colon).Trim(), inner.Substring(colon + 1));
    }

    private static bool TryResolvePlaceholder(string inner, PlaceholderContext ctx, out string value)
    {
        var (key, arg) = SplitInner(inner);
        value = string.Empty;
        if (key.Length == 0 || !KnownKeys.Contains(key)) return false;

        // Biçimler uygulamanın seçili diline göre; işletim sistemi bölgesine değil.
        var culture = ctx.Culture ?? CultureInfo.CurrentUICulture;

        try
        {
            return ResolveKnown(key, arg, ctx, culture, out value);
        }
        catch (FormatException)
        {
            // Kullanıcının yazdığı geçersiz tarih/saat biçimi uygulamayı düşürmesin; yer tutucu olduğu gibi kalır.
            value = string.Empty;
            return false;
        }
    }

    private static bool ResolveKnown(string key, string? arg, PlaceholderContext ctx, CultureInfo culture, out string value)
    {
        value = string.Empty;
        switch (key.ToLowerInvariant())
        {
            case "date":
                value = FormatDate(ctx.Now, arg, culture);
                return true;

            case "time":
                value = FormatTime(ctx.Now, arg, culture);
                return true;

            case "datetime":
                value = FormatDateTime(ctx.Now, arg, culture);
                return true;

            case "countdown":
            {
                var remaining = ctx.TargetTime.HasValue ? ctx.TargetTime.Value - ctx.Now : TimeSpan.Zero;
                value = FormatSpan(remaining, arg, culture);
                return true;
            }

            case "elapsed":
            {
                var elapsed = ctx.LastTriggeredAt.HasValue ? ctx.Now - ctx.LastTriggeredAt.Value : TimeSpan.Zero;
                value = FormatSpan(elapsed, arg, culture);
                return true;
            }

            case "triggercount":
            case "trigger_count":
            case "triggers":
                value = Math.Max(0, ctx.TriggerCount).ToString(culture);
                return true;

            case "snoozecount":
            case "snooze_count":
            case "snoozes":
                value = Math.Max(0, ctx.SnoozeCount).ToString(culture);
                return true;

            case "title":
                value = ctx.Title ?? string.Empty;
                return true;

            case "name":
                value = ctx.Name ?? string.Empty;
                return true;

            case "tags":
            {
                string sep = string.IsNullOrEmpty(arg) ? ", " : arg;
                value = string.Join(sep, ctx.Tags ?? Array.Empty<string>());
                return true;
            }

            case "random":
            {
                if (string.IsNullOrEmpty(arg)) return false;
                string[] options = arg.Split('|');
                if (options.Length == 0) return false;
                if (options.Length == 1)
                {
                    value = options[0];
                    return true;
                }
                int index = ctx.Sample ? 0 : (ctx.Random ?? Random.Shared).Next(options.Length);
                value = options[Math.Clamp(index, 0, options.Length - 1)];
                return true;
            }

            default:
                return false;
        }
    }

    private static string FormatDate(DateTime now, string? format, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(format)) format = "d";
        string f = format.Trim();
        return f.ToLowerInvariant() switch
        {
            "short" => now.ToString("d", culture),
            "long" => now.ToString("D", culture),
            "iso" => now.ToString("yyyy-MM-dd", culture),
            "full" => now.ToString("F", culture),
            _ => now.ToString(f, culture),
        };
    }

    private static string FormatTime(DateTime now, string? format, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(format)) format = "t";
        string f = format.Trim();
        return f.ToLowerInvariant() switch
        {
            "short" => now.ToString("t", culture),
            "seconds" => now.ToString("HH:mm:ss", culture),
            "long" => now.ToString("T", culture),
            "iso" => now.ToString("HH:mm:ss", culture),
            _ => now.ToString(f, culture),
        };
    }

    private static string FormatDateTime(DateTime now, string? format, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(format)) format = "g";
        string f = format.Trim();
        return f.ToLowerInvariant() switch
        {
            "short" => now.ToString("g", culture),
            "long" => now.ToString("f", culture),
            "iso" => now.ToString("yyyy-MM-dd HH:mm:ss", culture),
            "full" => now.ToString("F", culture),
            _ => now.ToString(f, culture),
        };
    }

    public static string FormatSpan(TimeSpan span, string? format, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.CurrentUICulture;
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;
        long totalSeconds = (long)Math.Floor(span.TotalSeconds);
        string mode = (format ?? string.Empty).Trim().ToLowerInvariant();

        if (mode is "seconds" or "totalseconds" or "s")
            return totalSeconds.ToString(culture);

        if (mode == "clock")
        {
            if (span.Days > 0)
                return string.Format(culture, "{0}.{1:00}:{2:00}:{3:00}", span.Days, span.Hours, span.Minutes, span.Seconds);
            return string.Format(culture, "{0:00}:{1:00}:{2:00}", (int)span.TotalHours, span.Minutes, span.Seconds);
        }

        if (mode == "short")
        {
            if (totalSeconds >= 86400) return Strings.Get("Duration_Day", totalSeconds / 86400);
            if (totalSeconds >= 3600) return Strings.Get("Duration_Hour", totalSeconds / 3600);
            if (totalSeconds >= 60) return Strings.Get("Duration_Minute", totalSeconds / 60);
            return Strings.Get("Duration_Second", totalSeconds);
        }

        // Varsayılan/uzun biçim: dolu bileşenler, aktif dile göre.
        long days = totalSeconds / 86400;
        long hours = (totalSeconds % 86400) / 3600;
        long minutes = (totalSeconds % 3600) / 60;
        long seconds = totalSeconds % 60;
        var parts = new List<string>();
        if (days > 0) parts.Add(Strings.Get("Duration_Day", days));
        if (hours > 0) parts.Add(Strings.Get("Duration_Hour", hours));
        if (minutes > 0) parts.Add(Strings.Get("Duration_Minute", minutes));
        if (seconds > 0 || parts.Count == 0) parts.Add(Strings.Get("Duration_Second", seconds));
        return string.Join(" ", parts);
    }
}
