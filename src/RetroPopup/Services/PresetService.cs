using System.Linq;
using RetroPopup.Models;

namespace RetroPopup.Services;

public enum PresetUpdatePlainChoice
{
    Update = 0,
    KeepOld = 1,
}

public enum PresetUpdateOverrideChoice
{
    KeepOverrides = 0,
    SwitchFull = 1,
    DetachKeepOld = 2,
}

public enum PresetDeleteChoice
{
    ReturnGlobal = 0,
    KeepCopy = 1,
}

public enum PresetNameError
{
    None = 0,
    Empty = 1,
    Duplicate = 2,
}

/// <summary>
/// Preset oluşturma/güncelleme/silme karar matrisinin UI'dan bağımsız, test edilebilir mantığı.
/// </summary>
public static class PresetService
{
    public static List<Reminder> GetUsers(ReminderStore store, Guid presetId) =>
        store.Reminders.Where(r => r != null && r.PresetId == presetId).ToList();

    public static (List<Reminder> Plain, List<Reminder> WithOverrides) SplitUsers(ReminderStore store, Guid presetId)
    {
        var users = GetUsers(store, presetId);
        var plain = users.Where(r => r.AppearanceOverride?.HasLocalOverrides() != true).ToList();
        var exceptions = users.Where(r => r.AppearanceOverride?.HasLocalOverrides() == true).ToList();
        return (plain, exceptions);
    }

    public static PresetNameError ValidateName(string? name, Guid? excludeId, IEnumerable<ThemePreset>? presets)
    {
        string trimmed = (name ?? string.Empty).Trim();
        if (trimmed.Length == 0) return PresetNameError.Empty;
        if (presets != null &&
            presets.Any(p => p != null && p.Id != excludeId &&
                             string.Equals((p.Name ?? string.Empty).Trim(), trimmed, StringComparison.OrdinalIgnoreCase)))
            return PresetNameError.Duplicate;
        return PresetNameError.None;
    }

    /// <summary>Yeni preseti doğrular ve ekler; ad geçersizse null döner.</summary>
    public static ThemePreset? CreatePreset(ReminderStore store, string? name, PopupConfig snapshot)
    {
        store.Presets ??= new List<ThemePreset>();
        if (ValidateName(name, null, store.Presets) != PresetNameError.None) return null;

        var now = DateTime.Now;
        var preset = new ThemePreset
        {
            Id = Guid.NewGuid(),
            Name = name!.Trim(),
            Config = PopupConfigResolver.CreateAppearanceSnapshot(snapshot),
            CreatedAt = now,
            UpdatedAt = now,
        };
        store.Presets.Add(preset);
        return preset;
    }

    /// <summary>
    /// Preset adı/anlık görüntüsünü günceller ve etkilenen hatırlatıcılar için seçilen kararları uygular.
    /// Karar eksik veya geçersizse hiçbir değişiklik yapmaz ve false döner.
    /// </summary>
    public static bool ApplyUpdate(ReminderStore store, Guid presetId, PopupConfig global,
        string? newName, PopupConfig newSnapshot,
        PresetUpdatePlainChoice? plainChoice, PresetUpdateOverrideChoice? overrideChoice)
    {
        var preset = store.Presets?.FirstOrDefault(p => p != null && p.Id == presetId);
        if (preset == null) return false;

        if (newName != null && ValidateName(newName, presetId, store.Presets) != PresetNameError.None)
            return false;

        var (plain, exceptions) = SplitUsers(store, presetId);
        if (plain.Count > 0 && plainChoice == null) return false;
        if (exceptions.Count > 0 && overrideChoice == null) return false;

        if (overrideChoice.HasValue && !Enum.IsDefined(overrideChoice.Value)) return false;
        if (plainChoice.HasValue && !Enum.IsDefined(plainChoice.Value)) return false;

        var oldSnapshot = preset.Config?.Clone() ?? new PopupConfig();
        if (newName != null) preset.Name = newName.Trim();
        preset.Config = PopupConfigResolver.CreateAppearanceSnapshot(newSnapshot);
        preset.UpdatedAt = DateTime.Now;

        if (plainChoice == PresetUpdatePlainChoice.KeepOld)
        {
            foreach (var reminder in plain)
                DetachKeepingOld(reminder, oldSnapshot, global);
        }

        if (overrideChoice.HasValue)
        {
            foreach (var reminder in exceptions)
            {
                switch (overrideChoice.Value)
                {
                    case PresetUpdateOverrideChoice.KeepOverrides:
                        break;
                    case PresetUpdateOverrideChoice.SwitchFull:
                        reminder.AppearanceOverride = null;
                        reminder.UseGlobalColorsWithTheme = false;
                        break;
                    case PresetUpdateOverrideChoice.DetachKeepOld:
                        DetachKeepingOld(reminder, oldSnapshot, global);
                        break;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Preseti siler. Kullanan varsa kullanıcı kararı zorunludur:
    /// ReturnGlobal = PresetId temizlenir, yerel override'lar korunur.
    /// KeepCopy = o anki etkin görünüm tam override kopyasına dönüştürülür.
    /// </summary>
    public static bool DeletePreset(ReminderStore store, Guid presetId, PopupConfig global, PresetDeleteChoice? usersChoice)
    {
        var preset = store.Presets?.FirstOrDefault(p => p != null && p.Id == presetId);
        if (preset == null) return false;

        var users = GetUsers(store, presetId);
        if (users.Count > 0)
        {
            if (usersChoice == null || !Enum.IsDefined(usersChoice.Value)) return false;
            var oldSnapshot = preset.Config?.Clone() ?? new PopupConfig();
            foreach (var reminder in users)
            {
                switch (usersChoice.Value)
                {
                    case PresetDeleteChoice.ReturnGlobal:
                        reminder.PresetId = null;
                        break;
                    case PresetDeleteChoice.KeepCopy:
                        DetachKeepingOld(reminder, oldSnapshot, global);
                        break;
                }
            }
        }

        store.Presets!.Remove(preset);
        return true;
    }

    private static void DetachKeepingOld(Reminder reminder, PopupConfig oldSnapshot, PopupConfig global)
    {
        var oldEffective = PopupConfigResolver.ResolveAppearanceFromBase(
            global, oldSnapshot, reminder.AppearanceOverride, reminder.UseGlobalColorsWithTheme);
        reminder.PresetId = null;
        reminder.AppearanceOverride = AppearanceOverride.FromConfig(oldEffective);
        reminder.UseGlobalColorsWithTheme = false;
    }
}
