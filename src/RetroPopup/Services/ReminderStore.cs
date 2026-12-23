using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using RetroPopup.Properties;

using RetroPopup.Models;

namespace RetroPopup.Services;

/// <summary>
/// Tüm hatırlatıcılar ve uygulama geneli hatırlatıcı ayarları.
/// </summary>
public sealed class ReminderStore
{
    public List<Reminder> Reminders { get; set; } = new();

    /// <summary>Tüm hatırlatıcılar geçici olarak duraklatıldı mı?</summary>
    public bool Paused { get; set; }

    /// <summary>Popup'taki ilk "ertele" düğmesinin süresi (dakika).</summary>
    public int SnoozeMinutes { get; set; } = 5;

    /// <summary>Popup'taki ikinci "ertele" düğmesinin süresi (dakika). 0 = ikinci düğme yok.</summary>
    public int SnoozeMinutesSecondary { get; set; } = 60;
}

public static class ReminderStoreManager
{
    private static string StorePath => System.IO.Path.Combine(ConfigManager.ConfigDirectory, "reminders.json");

    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }

    public static bool Exists() => System.IO.File.Exists(StorePath);

    public static ReminderStore Load()
    {
        if (!System.IO.File.Exists(StorePath))
        {
            var fresh = new ReminderStore();
            Normalize(fresh);
            return fresh;
        }

        try
        {
            string json = System.IO.File.ReadAllText(StorePath);
            var store = JsonSerializer.Deserialize<ReminderStore>(json, Options) ?? new ReminderStore();
            Normalize(store);
            return store;
        }
        catch
        {
            ConfigManager.TryBackupCorruptFile(StorePath);
            var fresh = new ReminderStore();
            Normalize(fresh);
            return fresh;
        }
    }

    public static void Save(ReminderStore store)
    {
        ConfigManager.WriteAtomic(StorePath, JsonSerializer.Serialize(store, Options));
    }

    public static ReminderStore Clone(ReminderStore source)
    {
        var json = JsonSerializer.Serialize(source, Options);
        return JsonSerializer.Deserialize<ReminderStore>(json, Options) ?? new ReminderStore();
    }

    /// <summary>
    /// Diskten veya arayüzden gelen verileri güvenli aralıklara çeker.
    /// </summary>
    public static void Normalize(ReminderStore store)
    {
        store.Reminders ??= new List<Reminder>();
        if (store.SnoozeMinutes < 1 || store.SnoozeMinutes > 240) store.SnoozeMinutes = 5;
        store.SnoozeMinutesSecondary = Math.Clamp(store.SnoozeMinutesSecondary, 0, 1440);

        var now = DateTime.Now;
        foreach (var r in store.Reminders)
        {
            if (r.Id == Guid.Empty) r.Id = Guid.NewGuid();
            r.Title ??= string.Empty;
            r.Name ??= string.Empty;
            r.Message ??= string.Empty;
            r.ButtonText ??= Strings.Get("DefaultButtonText");
            r.ActionUrl ??= string.Empty;

            var normalizedTimes = new List<string>();
            if (r.Times != null)
            {
                foreach (var text in r.Times)
                {
                    if (ReminderSchedule.TryParseTimeOfDay(text, out var time))
                    {
                        string formatted = ReminderSchedule.FormatTime(time);
                        if (!normalizedTimes.Contains(formatted)) normalizedTimes.Add(formatted);
                    }
                }
            }
            normalizedTimes.Sort(StringComparer.Ordinal);
            r.Times = normalizedTimes;
            if (r.Kind == ScheduleKind.Daily && r.Times.Count == 0) r.Times.Add("09:00");

            r.Days ??= new List<DayOfWeek>();
            r.Days = r.Days.Distinct().ToList();

            r.IntervalMinutes = Math.Clamp(r.IntervalMinutes <= 0 ? 60 : r.IntervalMinutes, 1, 7 * 24 * 60);
            if (!ReminderSchedule.TryParseTimeOfDay(r.ActiveFrom, out _)) r.ActiveFrom = "09:00";
            if (!ReminderSchedule.TryParseTimeOfDay(r.ActiveTo, out _)) r.ActiveTo = "18:00";

            if (r.Kind == ScheduleKind.Interval)
            {
                // Sayaç dakika başına hizalı olsun; aksi halde kaydetme saniyesi
                // her tetiklemeye kayma olarak yansır (ör. 04:48:00 yerine 04:48:27).
                var anchor = r.Anchor ?? r.LastTriggeredAt ?? now;
                r.Anchor = ReminderSchedule.TruncateToMinute(anchor);
            }
        }
    }
}
