using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using RetroPopup.Models;
using RetroPopup.Rendering;
using RetroPopup.Properties;

namespace RetroPopup.Services;

public sealed class ExportScopeInfo
{
    public bool IncludeReminders { get; set; }
    public bool IncludePresets { get; set; }
    public bool IncludeTags { get; set; }
    public bool IncludeGlobalSettings { get; set; }
    public List<Guid> SelectedReminderIds { get; set; } = new();
    public Guid? TagFilterId { get; set; }
    public bool DependenciesIncluded { get; set; } = true;
}

public sealed class ExportGlobalSettings
{
    public PopupConfig Config { get; set; } = new();
    public int SnoozeMinutes { get; set; } = 5;
    public int SnoozeMinutesSecondary { get; set; } = 60;
    public bool Paused { get; set; }
}

/// <summary>Sürümlenmiş dışa aktarma zarfı.</summary>
public sealed class ExportEnvelope
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string AppVersion { get; set; } = DefaultAppVersion();
    public ExportScopeInfo Scope { get; set; } = new();
    public List<Reminder> Reminders { get; set; } = new();
    public List<ThemePreset> Presets { get; set; } = new();
    public List<Tag> Tags { get; set; } = new();
    public ExportGlobalSettings? GlobalSettings { get; set; }

    public static string DefaultAppVersion()
    {
        try
        {
            var asm = typeof(ExportEnvelope).Assembly;
            var info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (!string.IsNullOrWhiteSpace(info)) return info;
            return asm.GetName().Version?.ToString() ?? "1.0.0";
        }
        catch
        {
            return "1.0.0";
        }
    }
}

public sealed class ExportRequest
{
    public bool IncludeReminders { get; set; } = true;
    public bool IncludePresets { get; set; } = false;
    public bool IncludeTags { get; set; } = false;
    public bool IncludeGlobalSettings { get; set; } = false;

    /// <summary>Doluysa yalnızca bu hatırlatıcılar seçilir.</summary>
    public List<Guid>? SelectedReminderIds { get; set; }

    /// <summary>Doluysa yalnızca bu etikete sahip hatırlatıcılar seçilir.</summary>
    public Guid? TagFilterId { get; set; }

    /// <summary>Kapsam dışındaki kaynak/preset/etiket bağımlılıkları zarfın içine eklenir.</summary>
    public bool IncludeDependencies { get; set; } = true;

    /// <summary>
    /// Paylaşım modu: kişisel çalışma durumu (erteleme, bekleyen zincir kayıtları, sayaçlar, duraklatma)
    /// dışa aktarılmaz. Yedekleme için kapalı bırakılır.
    /// </summary>
    public bool ShareMode { get; set; }
}

public sealed class DependencyReport
{
    public List<Guid> AddedReminderIds { get; } = new();
    public List<Guid> AddedPresetIds { get; } = new();
    public List<Guid> AddedTagIds { get; } = new();
    public List<Guid> SkippedSourceRefs { get; } = new();
    public List<Guid> SkippedPresetRefs { get; } = new();
    public List<Guid> SkippedTagRefs { get; } = new();

    public bool HasSkipped => SkippedSourceRefs.Count + SkippedPresetRefs.Count + SkippedTagRefs.Count > 0;
    public bool AddedAny => AddedReminderIds.Count + AddedPresetIds.Count + AddedTagIds.Count > 0;
}

public sealed class ExportResult
{
    public ExportEnvelope Envelope { get; init; } = new();
    public DependencyReport Dependencies { get; init; } = new();
}

public enum ImportCollisionPolicy
{
    Merge = 0,
    NewCopy = 1,
    Replace = 2,
}

public sealed class ImportOptions
{
    public ImportCollisionPolicy CollisionPolicy { get; set; } = ImportCollisionPolicy.NewCopy;
}

public enum TransferErrorCode
{
    None = 0,
    InvalidJson,
    UnsupportedVersion,
    InvalidEnvelope,
    InvalidReminder,
    InvalidPreset,
    InvalidTag,
    InvalidOptions,
    ApplyFailed,
}

public sealed class ImportSummary
{
    public int RemindersAdded { get; set; }
    public int RemindersUpdated { get; set; }
    public int RemindersReplaced { get; set; }
    public int PresetsAdded { get; set; }
    public int PresetsUpdated { get; set; }
    public int PresetsReplaced { get; set; }
    public int TagsAdded { get; set; }
    public int TagsUpdated { get; set; }
    public int TagsReplaced { get; set; }
    public bool GlobalSettingsApplied { get; set; }
    public Dictionary<Guid, Guid> ReminderIdMap { get; } = new();
    public Dictionary<Guid, Guid> PresetIdMap { get; } = new();
    public Dictionary<Guid, Guid> TagIdMap { get; } = new();
}

public sealed class ImportResult
{
    public bool Success { get; init; }
    public TransferErrorCode ErrorCode { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
    public ImportSummary Summary { get; init; } = new();

    public static ImportResult Fail(TransferErrorCode code) => new()
    {
        Success = false,
        ErrorCode = code,
        ErrorMessage = TransferService.GetErrorMessage(code),
    };
}

/// <summary>
/// Sürümlenmiş JSON dışa/içe aktarma. İçe aktarma önce geçici bir kopya üzerinde
/// çalışır; doğrulama veya uygulama başarısız olursa mevcut verilere dokunulmaz.
/// </summary>
public static class TransferService
{
    private static readonly JsonSerializerOptions EnvelopeOptions = CreateOptions();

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

    public static string GetErrorMessage(TransferErrorCode code) => code switch
    {
        TransferErrorCode.UnsupportedVersion => Strings.Get("TransferError_UnsupportedVersion"),
        TransferErrorCode.InvalidEnvelope => Strings.Get("TransferError_InvalidEnvelope"),
        TransferErrorCode.InvalidReminder => Strings.Get("TransferError_InvalidReminder"),
        TransferErrorCode.InvalidPreset => Strings.Get("TransferError_InvalidPreset"),
        TransferErrorCode.InvalidTag => Strings.Get("TransferError_InvalidTag"),
        TransferErrorCode.InvalidOptions => Strings.Get("TransferError_InvalidOptions"),
        TransferErrorCode.ApplyFailed => Strings.Get("TransferError_ApplyFailed"),
        TransferErrorCode.InvalidJson => Strings.Get("TransferError_InvalidJson"),
        _ => Strings.Get("TransferError_InvalidEnvelope"),
    };

    public static ExportResult BuildExport(ReminderStore store, PopupConfig config, ExportRequest request)
    {
        store ??= new ReminderStore();
        config ??= new PopupConfig();
        request ??= new ExportRequest();

        var clone = ReminderStoreManager.Clone(store);
        var report = new DependencyReport();
        var selectedReminders = new List<Reminder>();

        if (request.IncludeReminders)
        {
            if (request.TagFilterId.HasValue)
                selectedReminders = clone.Reminders.Where(r => r.TagIds != null && r.TagIds.Contains(request.TagFilterId.Value)).ToList();
            else if (request.SelectedReminderIds != null && request.SelectedReminderIds.Count > 0)
            {
                var wanted = new HashSet<Guid>(request.SelectedReminderIds);
                selectedReminders = clone.Reminders.Where(r => wanted.Contains(r.Id)).ToList();
            }
            else
                selectedReminders = clone.Reminders.ToList();

            var selectedIds = new HashSet<Guid>(selectedReminders.Select(r => r.Id));
            var queue = new Queue<Reminder>(selectedReminders);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                var currentSources = current.Sources ??= new List<Guid>();
                foreach (var sourceId in currentSources.Distinct().ToList())
                {
                    if (selectedIds.Contains(sourceId)) continue;
                    var source = clone.Reminders.FirstOrDefault(r => r.Id == sourceId);
                    if (source == null)
                    {
                        currentSources.Remove(sourceId);
                        current.SatisfiedSources?.Remove(sourceId);
                        current.PendingTriggers?.RemoveAll(p => p.SourceId == sourceId);
                        report.SkippedSourceRefs.Add(sourceId);
                        continue;
                    }

                    if (request.IncludeDependencies)
                    {
                        selectedIds.Add(source.Id);
                        selectedReminders.Add(source);
                        queue.Enqueue(source);
                        report.AddedReminderIds.Add(source.Id);
                    }
                    else
                    {
                        currentSources.Remove(sourceId);
                        current.SatisfiedSources?.Remove(sourceId);
                        current.PendingTriggers?.RemoveAll(p => p.SourceId == sourceId);
                        report.SkippedSourceRefs.Add(sourceId);
                    }
                }
            }
        }

        // Presetler: istenen tüm presetler veya hatırlatıcıların bağımlı oldukları.
        var selectedPresets = request.IncludePresets
            ? clone.Presets.ToList()
            : new List<ThemePreset>();
        var selectedPresetIds = new HashSet<Guid>(selectedPresets.Select(p => p.Id));
        if (selectedReminders.Count > 0)
        {
            foreach (var reminder in selectedReminders)
            {
                if (!reminder.PresetId.HasValue) continue;
                var presetId = reminder.PresetId.Value;
                if (selectedPresetIds.Contains(presetId)) continue;
                var preset = clone.Presets.FirstOrDefault(p => p.Id == presetId);
                if (preset == null)
                {
                    reminder.PresetId = null;
                    continue;
                }
                if (request.IncludeDependencies)
                {
                    selectedPresets.Add(preset);
                    selectedPresetIds.Add(presetId);
                    report.AddedPresetIds.Add(presetId);
                }
                else
                {
                    reminder.PresetId = null;
                    report.SkippedPresetRefs.Add(presetId);
                }
            }
        }

        // Etiketler
        var selectedTags = request.IncludeTags ? clone.Tags.ToList() : new List<Tag>();
        var selectedTagIds = new HashSet<Guid>(selectedTags.Select(t => t.Id));
        if (selectedReminders.Count > 0)
        {
            foreach (var reminder in selectedReminders)
            {
                reminder.TagIds ??= new List<Guid>();
                if (request.IncludeTags) continue;
                foreach (var tagId in reminder.TagIds.Distinct().ToList())
                {
                    if (selectedTagIds.Contains(tagId)) continue;
                    var tag = clone.Tags.FirstOrDefault(t => t.Id == tagId);
                    if (tag == null)
                    {
                        reminder.TagIds.Remove(tagId);
                        continue;
                    }
                    if (request.IncludeDependencies)
                    {
                        selectedTags.Add(tag);
                        selectedTagIds.Add(tagId);
                        report.AddedTagIds.Add(tagId);
                    }
                    else
                    {
                        reminder.TagIds.Remove(tagId);
                        report.SkippedTagRefs.Add(tagId);
                    }
                }
            }
        }

        if (request.ShareMode)
        {
            foreach (var reminder in selectedReminders)
            {
                reminder.SnoozeUntil = null;
                reminder.SnoozeCount = 0;
                reminder.TriggerCount = 0;
                reminder.PendingTriggers = new List<PendingTrigger>();
                reminder.SatisfiedSources = new Dictionary<Guid, DateTime>();

                if (reminder.AppearanceOverride is { } appearance)
                {
                    appearance.SoundPath = WithoutLocalPath(appearance.SoundPath);
                    appearance.AvatarImagePath = WithoutLocalPath(appearance.AvatarImagePath);
                    appearance.MsnLogoPath = WithoutLocalPath(appearance.MsnLogoPath);
                }
            }

            foreach (var preset in selectedPresets)
                StripLocalPaths(preset.Config);
        }

        var exportedConfig = request.IncludeGlobalSettings ? config.Clone() : null;
        if (request.ShareMode && exportedConfig != null) StripLocalPaths(exportedConfig);

        var envelope = new ExportEnvelope
        {
            SchemaVersion = ExportEnvelope.CurrentSchemaVersion,
            CreatedAt = DateTime.Now,
            AppVersion = ExportEnvelope.DefaultAppVersion(),
            Scope = new ExportScopeInfo
            {
                IncludeReminders = request.IncludeReminders,
                IncludePresets = request.IncludePresets || selectedPresets.Count > 0,
                IncludeTags = request.IncludeTags || selectedTags.Count > 0,
                IncludeGlobalSettings = request.IncludeGlobalSettings,
                SelectedReminderIds = request.SelectedReminderIds?.ToList() ?? new List<Guid>(),
                TagFilterId = request.TagFilterId,
                DependenciesIncluded = request.IncludeDependencies,
            },
            Reminders = selectedReminders,
            Presets = selectedPresets,
            Tags = selectedTags,
            GlobalSettings = exportedConfig != null
                ? new ExportGlobalSettings
                {
                    Config = exportedConfig,
                    SnoozeMinutes = store.SnoozeMinutes,
                    SnoozeMinutesSecondary = store.SnoozeMinutesSecondary,
                    Paused = !request.ShareMode && store.Paused,
                }
                : null,
        };

        return new ExportResult { Envelope = envelope, Dependencies = report };
    }

    public static string Serialize(ExportEnvelope envelope) =>
        JsonSerializer.Serialize(envelope, EnvelopeOptions);

    public static bool TryParse(string json, out ExportEnvelope? envelope, out TransferErrorCode error)
    {
        envelope = null;
        error = TransferErrorCode.None;
        if (string.IsNullOrWhiteSpace(json))
        {
            error = TransferErrorCode.InvalidJson;
            return false;
        }

        try
        {
            envelope = JsonSerializer.Deserialize<ExportEnvelope>(json, EnvelopeOptions);
            if (envelope == null)
            {
                error = TransferErrorCode.InvalidJson;
                return false;
            }
            return true;
        }
        catch (JsonException)
        {
            error = TransferErrorCode.InvalidJson;
            return false;
        }
        catch (NotSupportedException)
        {
            error = TransferErrorCode.InvalidJson;
            return false;
        }
    }

    public static ImportResult ImportJson(ReminderStore targetStore, PopupConfig targetConfig, string json,
        ImportOptions? options = null)
    {
        if (!TryParse(json, out var envelope, out var parseError))
            return ImportResult.Fail(parseError);
        return ApplyImport(targetStore, targetConfig, envelope!, options ?? new ImportOptions());
    }

    public static ImportResult ApplyImport(ReminderStore targetStore, PopupConfig targetConfig,
        ExportEnvelope envelope, ImportOptions? options = null)
    {
        if (targetStore == null || targetConfig == null || envelope == null)
            return ImportResult.Fail(TransferErrorCode.InvalidEnvelope);

        options ??= new ImportOptions();
        if (!Enum.IsDefined(options.CollisionPolicy))
            return ImportResult.Fail(TransferErrorCode.InvalidOptions);
        if (envelope.SchemaVersion != ExportEnvelope.CurrentSchemaVersion)
            return ImportResult.Fail(TransferErrorCode.UnsupportedVersion);

        envelope.Reminders ??= new List<Reminder>();
        envelope.Presets ??= new List<ThemePreset>();
        envelope.Tags ??= new List<Tag>();
        if (!ValidateEnvelope(envelope, out var validationError))
            return ImportResult.Fail(validationError);

        try
        {
            return ApplyValidatedImport(targetStore, targetConfig, envelope, options);
        }
        catch
        {
            return ImportResult.Fail(TransferErrorCode.ApplyFailed);
        }
    }

    private static bool ValidateEnvelope(ExportEnvelope envelope, out TransferErrorCode error)
    {
        error = TransferErrorCode.None;
        if (envelope.Scope == null)
        {
            error = TransferErrorCode.InvalidEnvelope;
            return false;
        }

        var seenReminders = new HashSet<Guid>();
        foreach (var reminder in envelope.Reminders)
        {
            if (reminder == null || reminder.Id == Guid.Empty || !seenReminders.Add(reminder.Id))
            {
                error = TransferErrorCode.InvalidReminder;
                return false;
            }
        }

        var seenPresets = new HashSet<Guid>();
        foreach (var preset in envelope.Presets)
        {
            if (preset == null || preset.Id == Guid.Empty || preset.Config == null || !seenPresets.Add(preset.Id))
            {
                error = TransferErrorCode.InvalidPreset;
                return false;
            }
        }

        var seenTags = new HashSet<Guid>();
        foreach (var tag in envelope.Tags)
        {
            if (tag == null || tag.Id == Guid.Empty || !seenTags.Add(tag.Id))
            {
                error = TransferErrorCode.InvalidTag;
                return false;
            }
        }

        if (envelope.GlobalSettings != null && envelope.GlobalSettings.Config == null)
        {
            error = TransferErrorCode.InvalidEnvelope;
            return false;
        }

        return true;
    }

    private static ImportResult ApplyValidatedImport(ReminderStore targetStore, PopupConfig targetConfig,
        ExportEnvelope envelope, ImportOptions options)
    {
        var summary = new ImportSummary();
        var candidate = ReminderStoreManager.Clone(targetStore);
        var candidateConfig = targetConfig.Clone();
        var policy = options.CollisionPolicy;

        // 1) Etiketler
        var importedTags = envelope.Tags.Select(CloneTag).ToList();
        var tagMap = summary.TagIdMap;
        foreach (var tag in importedTags)
        {
            var existing = candidate.Tags.FirstOrDefault(t => t != null && t.Id == tag.Id);
            if (existing == null)
            {
                candidate.Tags.Add(tag);
                tagMap[tag.Id] = tag.Id;
                summary.TagsAdded++;
                continue;
            }

            switch (policy)
            {
                case ImportCollisionPolicy.Merge:
                    existing.Name = tag.Name;
                    existing.Color = tag.Color;
                    existing.Icon = tag.Icon;
                    tagMap[tag.Id] = tag.Id;
                    summary.TagsUpdated++;
                    break;

                case ImportCollisionPolicy.Replace:
                {
                    int index = candidate.Tags.IndexOf(existing);
                    if (index >= 0) candidate.Tags[index] = tag;
                    tagMap[tag.Id] = tag.Id;
                    summary.TagsReplaced++;
                    break;
                }

                default:
                {
                    var copy = CloneTag(tag);
                    copy.Id = Guid.NewGuid();
                    candidate.Tags.Add(copy);
                    tagMap[tag.Id] = copy.Id;
                    summary.TagsAdded++;
                    break;
                }
            }
        }

        // 2) Presetler
        var importedPresets = envelope.Presets.Select(ClonePreset).ToList();
        var presetMap = summary.PresetIdMap;
        foreach (var preset in importedPresets)
        {
            var existing = candidate.Presets.FirstOrDefault(p => p != null && p.Id == preset.Id);
            KeepLocalPaths(preset.Config, existing?.Config ?? targetConfig);
            if (existing == null)
            {
                candidate.Presets.Add(preset);
                presetMap[preset.Id] = preset.Id;
                summary.PresetsAdded++;
                continue;
            }

            switch (policy)
            {
                case ImportCollisionPolicy.Merge:
                    existing.Name = preset.Name;
                    existing.Config = preset.Config;
                    existing.UpdatedAt = preset.UpdatedAt;
                    presetMap[preset.Id] = preset.Id;
                    summary.PresetsUpdated++;
                    break;

                case ImportCollisionPolicy.Replace:
                {
                    int index = candidate.Presets.IndexOf(existing);
                    if (index >= 0) candidate.Presets[index] = preset;
                    presetMap[preset.Id] = preset.Id;
                    summary.PresetsReplaced++;
                    break;
                }

                default:
                {
                    var copy = ClonePreset(preset);
                    copy.Id = Guid.NewGuid();
                    candidate.Presets.Add(copy);
                    presetMap[preset.Id] = copy.Id;
                    summary.PresetsAdded++;
                    break;
                }
            }
        }

        // 3) Hatırlatıcılar: önce hedef kimlikleri belirle, sonra referansları eşle.
        var importedReminders = envelope.Reminders.Select(CloneReminder).ToList();
        var reminderMap = summary.ReminderIdMap;
        var entries = new List<ReminderImportEntry>();
        foreach (var reminder in importedReminders)
        {
            var existing = candidate.Reminders.FirstOrDefault(r => r.Id == reminder.Id);
            ImportCollisionPolicy mode = existing == null ? ImportCollisionPolicy.NewCopy : policy;
            Guid targetId = reminder.Id;
            if (existing != null && policy == ImportCollisionPolicy.NewCopy)
            {
                targetId = Guid.NewGuid();
                reminderMap[reminder.Id] = targetId;
            }
            else
            {
                reminderMap[reminder.Id] = targetId;
            }
            entries.Add(new ReminderImportEntry(reminder, existing, mode, targetId));
        }

        Guid MapReminder(Guid oldId) => reminderMap.TryGetValue(oldId, out var mapped) ? mapped : oldId;
        Guid MapPreset(Guid oldId) => presetMap.TryGetValue(oldId, out var mapped) ? mapped : oldId;
        Guid MapTag(Guid oldId) => tagMap.TryGetValue(oldId, out var mapped) ? mapped : oldId;

        var now = DateTime.Now;
        foreach (var entry in entries)
        {
            var reminder = entry.Reminder;
            reminder.Id = entry.TargetId;
            if (reminder.PresetId.HasValue)
                reminder.PresetId = MapPreset(reminder.PresetId.Value);
            reminder.TagIds = (reminder.TagIds ?? new List<Guid>())
                .Select(MapTag)
                .Distinct()
                .ToList();

            reminder.Sources = (reminder.Sources ?? new List<Guid>())
                .Select(MapReminder)
                .Where(id => id != reminder.Id)
                .Distinct()
                .ToList();

            if (reminder.SatisfiedSources != null)
            {
                var mappedSatisfied = new Dictionary<Guid, DateTime>();
                foreach (var pair in reminder.SatisfiedSources)
                    mappedSatisfied[MapReminder(pair.Key)] = pair.Value;
                reminder.SatisfiedSources = mappedSatisfied;
            }
            if (reminder.PendingTriggers != null)
            {
                foreach (var pending in reminder.PendingTriggers)
                {
                    if (pending.Id == Guid.Empty) pending.Id = Guid.NewGuid();
                    if (pending.SourceId.HasValue) pending.SourceId = MapReminder(pending.SourceId.Value);
                }
            }

            if (entry.Mode != ImportCollisionPolicy.Merge)
                ReminderRuntimeState.PrepareImported(reminder, now);

            if (entry.Existing == null)
            {
                candidate.Reminders.Add(reminder);
                summary.RemindersAdded++;
                continue;
            }

            if (entry.Mode == ImportCollisionPolicy.NewCopy)
            {
                candidate.Reminders.Add(reminder);
                summary.RemindersAdded++;
            }
            else if (entry.Mode == ImportCollisionPolicy.Replace)
            {
                int index = candidate.Reminders.IndexOf(entry.Existing);
                if (index >= 0) candidate.Reminders[index] = reminder;
                summary.RemindersReplaced++;
            }
            else // Merge: tanım alanlarını güncelle; zamanlama aynıysa mevcut çalışma durumunu koru.
            {
                var existing = entry.Existing;
                string oldSignature = ReminderSchedule.Signature(existing);
                bool reenabled = !existing.Enabled && reminder.Enabled;
                existing.Title = reminder.Title;
                existing.Name = reminder.Name;
                existing.Message = reminder.Message;
                existing.ButtonText = reminder.ButtonText;
                existing.ActionUrl = reminder.ActionUrl;
                existing.Enabled = reminder.Enabled;
                existing.Kind = reminder.Kind;
                existing.OneTimeAt = reminder.OneTimeAt;
                existing.Times = reminder.Times;
                existing.Days = reminder.Days;
                existing.IntervalMinutes = reminder.IntervalMinutes;
                existing.IntervalSeconds = reminder.IntervalSeconds;
                existing.UseActiveHours = reminder.UseActiveHours;
                existing.ActiveFrom = reminder.ActiveFrom;
                existing.ActiveTo = reminder.ActiveTo;
                existing.Sources = reminder.Sources;
                existing.SourceRule = reminder.SourceRule;
                existing.DelaySeconds = reminder.DelaySeconds;
                existing.CountFrom = reminder.CountFrom;
                existing.CountAutoDismiss = reminder.CountAutoDismiss;
                existing.PresetId = reminder.PresetId;
                existing.AppearanceOverride = reminder.AppearanceOverride;
                existing.UseGlobalColorsWithTheme = reminder.UseGlobalColorsWithTheme;
                existing.Actions = reminder.Actions;
                existing.Snooze = reminder.Snooze;
                existing.TagIds = reminder.TagIds;

                // Eski kurala ait durum yeni kuralı susturmasın (ör. tamamlanmış kayda yeni tarih).
                bool scheduleChanged = oldSignature != ReminderSchedule.Signature(existing);
                if (scheduleChanged) ReminderRuntimeState.ResetForScheduleChange(existing, now);
                if (reenabled) ReminderRuntimeState.ResetForReenable(existing, now);
                if (scheduleChanged || reenabled) ReminderRuntimeState.CompletePastOneTime(existing, now);
                summary.RemindersUpdated++;
            }
        }

        // 4) Global ayarlar
        if (envelope.GlobalSettings != null)
        {
            var g = envelope.GlobalSettings;
            var importedConfig = (g.Config ?? new PopupConfig()).Clone();
            KeepLocalPaths(importedConfig, targetConfig);
            CopyConfig(importedConfig, candidateConfig);
            candidate.SnoozeMinutes = g.SnoozeMinutes;
            candidate.SnoozeMinutesSecondary = g.SnoozeMinutesSecondary;
            candidate.Paused = g.Paused;
            summary.GlobalSettingsApplied = true;
        }

        ReminderStoreManager.Normalize(candidate);
        ThemeCatalog.NormalizeConfig(candidateConfig);

        // 5) Atomik uygulama: tüm doğrulama/hesap bitti, hedefe yaz.
        targetStore.Reminders = candidate.Reminders;
        targetStore.Presets = candidate.Presets;
        targetStore.Tags = candidate.Tags;
        targetStore.Paused = candidate.Paused;
        targetStore.SnoozeMinutes = candidate.SnoozeMinutes;
        targetStore.SnoozeMinutesSecondary = candidate.SnoozeMinutesSecondary;
        CopyConfig(candidateConfig, targetConfig);

        return new ImportResult { Success = true, Summary = summary };
    }

    private sealed record ReminderImportEntry(Reminder Reminder, Reminder? Existing,
        ImportCollisionPolicy Mode, Guid TargetId);

    // Boş metin ("ses/avatar yok") ve gömülü avatar anahtarı dosya yolu değildir, aynen gider.
    private static string? WithoutLocalPath(string? path) =>
        string.IsNullOrWhiteSpace(path) ||
        string.Equals(path.Trim(), PopupRenderer.DefaultImageKey, StringComparison.OrdinalIgnoreCase)
            ? path
            : null;

    // Paylaşım modunda çıkarılan yol dosyaya null yazılır; içe aktaran kendi ayarını korur.
    private static void StripLocalPaths(PopupConfig config)
    {
        config.SoundPath = WithoutLocalPath(config.SoundPath)!;
        config.AvatarImagePath = WithoutLocalPath(config.AvatarImagePath)!;
        config.MsnLogoPath = WithoutLocalPath(config.MsnLogoPath)!;
    }

    private static void KeepLocalPaths(PopupConfig imported, PopupConfig local)
    {
        imported.SoundPath ??= local.SoundPath;
        imported.AvatarImagePath ??= local.AvatarImagePath;
        imported.MsnLogoPath ??= local.MsnLogoPath;
    }

    private static void CopyConfig(PopupConfig source, PopupConfig target)
    {
        target.Language = source.Language;
        target.Title = source.Title;
        target.Name = source.Name;
        target.Message = source.Message;
        target.ButtonText = source.ButtonText;
        target.AvatarImagePath = source.AvatarImagePath;
        target.MsnLogoPath = source.MsnLogoPath;
        target.ColorPrimary = source.ColorPrimary;
        target.ColorSecondary = source.ColorSecondary;
        target.ColorAccent = source.ColorAccent;
        target.ColorText = source.ColorText;
        target.ColorMessage = source.ColorMessage;
        target.ColorBorder = source.ColorBorder;
        target.Radius = source.Radius;
        target.Width = source.Width;
        target.Height = source.Height;
        target.FontSizeTitle = source.FontSizeTitle;
        target.FontSizeName = source.FontSizeName;
        target.FontSizeMessage = source.FontSizeMessage;
        target.FontSizeButton = source.FontSizeButton;
        target.DisplaySeconds = source.DisplaySeconds;
        target.AnimationSpeed = source.AnimationSpeed;
        target.Position = source.Position;
        target.PlaySound = source.PlaySound;
        target.SoundPath = source.SoundPath;
        target.Opacity = source.Opacity;
        target.Theme = source.Theme;
    }

    private static T CloneJson<T>(T value) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, EnvelopeOptions), EnvelopeOptions)!;

    private static Tag CloneTag(Tag tag) => new()
    {
        Id = tag.Id,
        Name = tag.Name,
        Color = tag.Color,
        Icon = tag.Icon,
    };

    private static ThemePreset ClonePreset(ThemePreset preset) => new()
    {
        Id = preset.Id,
        Name = preset.Name,
        Config = preset.Config?.Clone() ?? new PopupConfig(),
        CreatedAt = preset.CreatedAt,
        UpdatedAt = preset.UpdatedAt,
    };

    private static Reminder CloneReminder(Reminder reminder) => CloneJson(reminder);
}
