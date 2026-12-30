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

    /// <summary>Kullanıcı tanımlı tema/preset anlık görüntüleri.</summary>
    public List<ThemePreset> Presets { get; set; } = new();

    /// <summary>Kullanıcı tanımlı etiketler/kategoriler.</summary>
    public List<Tag> Tags { get; set; } = new();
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
            return Deserialize(json);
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
        ConfigManager.WriteAtomic(StorePath, Serialize(store));
    }

    /// <summary>Diskteki JSON ile aynı biçimde serileştirir (test ve dışa aktarma için).</summary>
    public static string Serialize(ReminderStore store) => JsonSerializer.Serialize(store, Options);

    /// <summary>Diskteki JSON ile aynı biçimde okur ve normalize eder.</summary>
    public static ReminderStore Deserialize(string json)
    {
        var store = JsonSerializer.Deserialize<ReminderStore>(json, Options) ?? new ReminderStore();
        Normalize(store);
        return store;
    }

    public static ReminderStore Clone(ReminderStore source)
    {
        var json = JsonSerializer.Serialize(source, Options);
        return JsonSerializer.Deserialize<ReminderStore>(json, Options) ?? new ReminderStore();
    }

    /// <summary>
    /// Diskten veya arayüzden gelen verileri güvenli aralıklara çeker,
    /// eski alanları yeni modele taşır ve referans bütünlüğünü sağlar.
    /// </summary>
    public static void Normalize(ReminderStore store)
    {
        store.Reminders ??= new List<Reminder>();
        if (store.SnoozeMinutes < 1 || store.SnoozeMinutes > 240) store.SnoozeMinutes = 5;
        store.SnoozeMinutesSecondary = Math.Clamp(store.SnoozeMinutesSecondary, 0, 1440);

        NormalizePresets(store);
        NormalizeTags(store);

        var now = DateTime.Now;
        var seenIds = new HashSet<Guid>();
        foreach (var r in store.Reminders)
        {
            if (r == null) continue;
            if (r.Id == Guid.Empty || !seenIds.Add(r.Id))
            {
                r.Id = Guid.NewGuid();
                seenIds.Add(r.Id);
            }

            r.Title ??= string.Empty;
            r.Name ??= string.Empty;
            r.Message ??= string.Empty;
            r.ButtonText ??= Strings.Get("DefaultButtonText");
            r.ActionUrl ??= string.Empty;

            // Tanınmayan zamanlama türü yanlışlıkla çalışmasın.
            if (!Enum.IsDefined(r.Kind))
            {
                r.Kind = ScheduleKind.OneTime;
                r.Enabled = false;
            }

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

            // IntervalMinutes -> IntervalSeconds migrasyonu
            int intervalSeconds = r.IntervalSeconds;
            if (intervalSeconds <= 0)
            {
                int legacyMinutes = r.IntervalMinutes <= 0 ? 60 : r.IntervalMinutes;
                intervalSeconds = legacyMinutes * 60;
            }
            intervalSeconds = Math.Clamp(intervalSeconds, 1, ReminderSchedule.MaxIntervalSeconds);
            r.IntervalSeconds = intervalSeconds;
            r.IntervalMinutes = intervalSeconds % 60 == 0 ? intervalSeconds / 60 : 0;

            TimeSpan activeFrom = ReminderSchedule.TryParseTimeOfDay(r.ActiveFrom, out var parsedFrom)
                ? parsedFrom : new TimeSpan(9, 0, 0);
            TimeSpan activeTo = ReminderSchedule.TryParseTimeOfDay(r.ActiveTo, out var parsedTo)
                ? parsedTo : new TimeSpan(18, 0, 0);
            r.ActiveFrom = ReminderSchedule.FormatTime(activeFrom);
            r.ActiveTo = ReminderSchedule.FormatTime(activeTo);

            if (r.Kind == ScheduleKind.Interval)
            {
                // Sayaç, aralık birimine göre hizalı olsun; saniye altı aralıklarda
                // saniye bileşeni korunur, tam dakika aralıklarında dakika başına yuvarlanır.
                var anchor = r.Anchor ?? r.LastTriggeredAt ?? now;
                r.Anchor = ReminderSchedule.AlignAnchor(anchor, intervalSeconds);
            }

            if (!Enum.IsDefined(r.SourceRule)) r.SourceRule = ChainSourceRule.Any;
            if (!Enum.IsDefined(r.CountFrom)) r.CountFrom = ChainCountFrom.Opened;
            r.DelaySeconds = Math.Clamp(r.DelaySeconds, 0, ReminderSchedule.MaxDelaySeconds);

            r.PendingTriggers ??= new List<PendingTrigger>();
            r.PendingTriggers.RemoveAll(p => p == null);
            foreach (var pending in r.PendingTriggers)
            {
                if (pending.Id == Guid.Empty) pending.Id = Guid.NewGuid();
                if (pending.CreatedAt == default) pending.CreatedAt = pending.DueAt;
            }
            r.SatisfiedSources ??= new Dictionary<Guid, DateTime>();

            r.TriggerCount = Math.Max(0, r.TriggerCount);
            r.SnoozeCount = Math.Max(0, r.SnoozeCount);

            // Görünüm referansları
            if (r.PresetId == Guid.Empty) r.PresetId = null;
            if (r.AppearanceOverride != null)
            {
                var appearance = r.AppearanceOverride;
                if (appearance.Theme != null)
                {
                    var definition = ThemeCatalog.Find(appearance.Theme);
                    appearance.Theme = definition?.Id;
                }
                if (!appearance.HasLocalOverrides()) r.AppearanceOverride = null;
            }

            NormalizeReminderExtras(r);
        }

        // Referans bütünlüğü: var olmayan kaynak, kendine referans ve boşları temizle.
        var existingIds = new HashSet<Guid>(store.Reminders.Where(r => r != null).Select(r => r.Id));
        var presetIds = new HashSet<Guid>(store.Presets.Where(p => p != null).Select(p => p.Id));
        var tagIds = new HashSet<Guid>(store.Tags.Where(t => t != null).Select(t => t.Id));
        foreach (var r in store.Reminders)
        {
            if (r == null) continue;
            if (r.PresetId.HasValue && !presetIds.Contains(r.PresetId.Value))
                r.PresetId = null;

            r.TagIds = (r.TagIds ?? new List<Guid>())
                .Where(t => t != Guid.Empty && tagIds.Contains(t))
                .Distinct()
                .ToList();

            r.Sources ??= new List<Guid>();
            r.Sources = r.Sources
                .Where(s => s != Guid.Empty && s != r.Id && existingIds.Contains(s))
                .Distinct()
                .ToList();

            if (r.SatisfiedSources != null)
            {
                foreach (var key in r.SatisfiedSources.Keys.Where(k => !r.Sources.Contains(k)).ToList())
                    r.SatisfiedSources.Remove(key);
            }

            if (r.Kind == ScheduleKind.Chained && r.Sources.Count == 0)
            {
                // Yetim bağımlı: devre dışı bırakılır, listede uyarıyla görünür.
                r.Enabled = false;
                r.PendingTriggers?.Clear();
                r.SatisfiedSources?.Clear();
            }
        }

        // Döngü koruması / onarımı: döngüyü oluşturan kenarı kaldır ve hatırlatıcıyı devre dışı bırak.
        for (int guard = 0; guard <= store.Reminders.Count; guard++)
        {
            var edge = FindCycleEdge(store.Reminders);
            if (edge == null) break;
            var owner = store.Reminders.FirstOrDefault(r => r.Id == edge.Value.OwnerId);
            if (owner == null) break;
            owner.Sources.Remove(edge.Value.SourceId);
            owner.SatisfiedSources.Remove(edge.Value.SourceId);
            owner.Enabled = false;
            if (owner.Sources.Count == 0)
            {
                owner.PendingTriggers.Clear();
                owner.SatisfiedSources.Clear();
            }
        }
    }

    private static void NormalizePresets(ReminderStore store)
    {
        store.Presets ??= new List<ThemePreset>();
        store.Presets.RemoveAll(p => p == null);

        var now = DateTime.Now;
        var seenIds = new HashSet<Guid>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var preset in store.Presets)
        {
            if (preset.Id == Guid.Empty || !seenIds.Add(preset.Id))
            {
                preset.Id = Guid.NewGuid();
                seenIds.Add(preset.Id);
            }

            string name = (preset.Name ?? string.Empty).Trim();
            if (name.Length == 0)
                name = Strings.Get("Preset_DefaultName");
            string unique = name;
            for (int suffix = 2; !seenNames.Add(unique); suffix++)
                unique = $"{name} ({suffix})";
            preset.Name = unique;

            preset.Config ??= new PopupConfig();
            ThemeCatalog.NormalizeConfig(preset.Config);
            if (preset.CreatedAt == default) preset.CreatedAt = now;
            if (preset.UpdatedAt == default) preset.UpdatedAt = preset.CreatedAt;
        }
    }

    private static void NormalizeTags(ReminderStore store)
    {
        store.Tags ??= new List<Tag>();
        store.Tags.RemoveAll(t => t == null);

        var seenIds = new HashSet<Guid>();
        foreach (var tag in store.Tags)
        {
            if (tag.Id == Guid.Empty || !seenIds.Add(tag.Id))
            {
                tag.Id = Guid.NewGuid();
                seenIds.Add(tag.Id);
            }

            tag.Name = (tag.Name ?? string.Empty).Trim();
            if (tag.Name.Length == 0) tag.Name = Strings.Get("Tag_Untitled");
            tag.Color = IsHexColor(tag.Color) ? tag.Color.Trim() : "#0078C7";
            tag.Icon = (tag.Icon ?? string.Empty).Trim();
        }
    }

    private static void NormalizeReminderExtras(Reminder r)
    {
        r.Actions ??= new List<ReminderAction>();
        r.Actions.RemoveAll(a => a == null);
        var actionIds = new HashSet<Guid>();
        foreach (var action in r.Actions)
        {
            if (action.Id == Guid.Empty || !actionIds.Add(action.Id))
            {
                action.Id = Guid.NewGuid();
                actionIds.Add(action.Id);
            }
            if (!Enum.IsDefined(action.Kind)) action.Kind = ReminderActionKind.Close;
            action.Label = (action.Label ?? string.Empty).Trim();
            action.Target = (action.Target ?? string.Empty).Trim();
            action.Arguments = (action.Arguments ?? string.Empty).Trim();
            action.AccentColor = IsHexColor(action.AccentColor) ? action.AccentColor.Trim() : string.Empty;
            action.Icon = (action.Icon ?? string.Empty).Trim();
            action.SnoozeSeconds = Math.Clamp(action.SnoozeSeconds <= 0 ? 300 : action.SnoozeSeconds,
                1, ReminderSchedule.MaxDelaySeconds);
        }

        // Eski tekli aksiyon alanları (ActionUrl + ButtonText) ilk aksiyona dönüştürülür.
        if (r.Actions.Count == 0)
        {
            string legacyUrl = (r.ActionUrl ?? string.Empty).Trim();
            string legacyLabel = string.IsNullOrWhiteSpace(r.ButtonText)
                ? Strings.Get("DefaultButtonText")
                : r.ButtonText!.Trim();
            r.Actions.Add(new ReminderAction
            {
                Kind = legacyUrl.Length > 0 ? ReminderActionKind.Url : ReminderActionKind.Close,
                Label = legacyLabel,
                Target = legacyUrl,
            });
        }

        // Okuma uyumluluğu: eski alanlar ilk aksiyonla senkron tutulur.
        var first = r.Actions[0];
        r.ButtonText = string.IsNullOrWhiteSpace(first.Label)
            ? (string.IsNullOrWhiteSpace(r.ButtonText) ? Strings.Get("DefaultButtonText") : r.ButtonText!.Trim())
            : first.Label;
        r.ActionUrl = first.Kind == ReminderActionKind.Url ? first.Target : string.Empty;

        r.Snooze ??= new SnoozeSettings();
        r.Snooze.ButtonCount = Math.Clamp(r.Snooze.ButtonCount, 0, 2);
        r.Snooze.DurationSeconds = Math.Clamp(r.Snooze.DurationSeconds, 0, ReminderSchedule.MaxDelaySeconds);
        r.Snooze.Duration2Seconds = Math.Clamp(r.Snooze.Duration2Seconds, 0, ReminderSchedule.MaxDelaySeconds);
        r.Snooze.Label = (r.Snooze.Label ?? string.Empty).Trim();
        r.Snooze.Label2 = (r.Snooze.Label2 ?? string.Empty).Trim();
        r.Snooze.MaxCount = Math.Clamp(r.Snooze.MaxCount, 0, 100000);

        r.TagIds ??= new List<Guid>();
        r.TagIds = r.TagIds.Distinct().ToList();
    }

    private static bool IsHexColor(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        string hex = value.Trim().TrimStart('#');
        if (hex.Length != 6 && hex.Length != 8) return false;
        return hex.All(c => Uri.IsHexDigit(c));
    }

    private static (Guid OwnerId, Guid SourceId)? FindCycleEdge(List<Reminder> reminders)
    {
        var byId = reminders.ToDictionary(r => r.Id);
        var state = new Dictionary<Guid, int>(); // 0 yok, 1 yığında, 2 tamam
        var stack = new List<Guid>();

        (Guid, Guid)? Visit(Guid id)
        {
            state[id] = 1;
            stack.Add(id);

            var reminder = byId[id];
            foreach (var sourceId in reminder.Sources)
            {
                if (!byId.ContainsKey(sourceId)) continue;
                int s = state.TryGetValue(sourceId, out int value) ? value : 0;
                if (s == 1)
                    return (id, sourceId);
                if (s == 0)
                {
                    var found = Visit(sourceId);
                    if (found != null) return found;
                }
            }

            stack.RemoveAt(stack.Count - 1);
            state[id] = 2;
            return null;
        }

        foreach (var reminder in reminders)
        {
            int s = state.TryGetValue(reminder.Id, out int value) ? value : 0;
            if (s != 0) continue;
            var found = Visit(reminder.Id);
            if (found != null) return found;
        }
        return null;
    }
}
