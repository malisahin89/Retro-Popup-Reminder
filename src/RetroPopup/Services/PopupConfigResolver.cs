using System.Linq;
using RetroPopup.Models;
using RetroPopup.Properties;

namespace RetroPopup.Services;

/// <summary>
/// Hatırlatıcının etkin popup görünümünü tek noktada çözer.
/// Global config ve preset'ler asla mutasyona uğratılmaz; daima klon üzerinde çalışılır.
/// Popup kuyruğu, test ve canlı önizleme aynı fonksiyonu kullanır.
/// </summary>
public static class PopupConfigResolver
{
    /// <summary>Hatırlatıcı için içerik + çözümlenmiş görünüm içeren etkin config'i döndürür.</summary>
    public static PopupConfig Resolve(PopupConfig global, Reminder reminder, IReadOnlyList<ThemePreset>? presets,
        PlaceholderContext? placeholderContext = null)
    {
        global ??= new PopupConfig();
        reminder ??= new Reminder();
        var result = ResolveAppearance(global, reminder.PresetId, reminder.AppearanceOverride,
            reminder.UseGlobalColorsWithTheme, presets);
        ApplyContent(result, reminder);
        if (placeholderContext != null)
        {
            result.Title = PlaceholderEngine.Resolve(result.Title, placeholderContext);
            result.Name = PlaceholderEngine.Resolve(result.Name, placeholderContext);
            result.Message = PlaceholderEngine.Resolve(result.Message, placeholderContext);
            result.ButtonText = PlaceholderEngine.Resolve(result.ButtonText, placeholderContext);
        }
        result.Language = Strings.NormalizeLanguageCode(global.Language);
        return result;
    }

    /// <summary>
    /// Popup, test ve canlı önizlemenin ortak kullandığı tam sunum: çözümlenmiş içerik,
    /// çoklu aksiyonlar ve erteleme butonları. Global/preset/hatırlatıcı nesneleri mutasyona uğratılmaz.
    /// </summary>
    public static ResolvedPopup ResolveForDisplay(PopupConfig global, Reminder reminder, ReminderStore? store,
        PlaceholderContext? context = null, bool sample = false)
    {
        global ??= new PopupConfig();
        reminder ??= new Reminder();
        store ??= new ReminderStore();

        var ctx = context ?? PlaceholderContext.ForReminder(reminder, store.Tags, null, sample);
        var config = Resolve(global, reminder, store.Presets, ctx);

        var unknown = new List<string>();
        void CollectUnknown(string? text)
        {
            foreach (string key in PlaceholderEngine.FindUnknownKeys(text))
                if (!unknown.Contains(key, StringComparer.OrdinalIgnoreCase)) unknown.Add(key);
        }

        CollectUnknown(reminder.Title);
        CollectUnknown(reminder.Name);
        CollectUnknown(reminder.Message);

        var explicitActions = (reminder.Actions ?? new List<ReminderAction>())
            .Where(a => a != null)
            .ToList();
        var rawActions = explicitActions.Count > 0
            ? explicitActions
            : new List<ReminderAction>
            {
                new()
                {
                    Kind = string.IsNullOrWhiteSpace(reminder.ActionUrl) ? ReminderActionKind.Close : ReminderActionKind.Url,
                    Label = reminder.ButtonText ?? string.Empty,
                    Target = reminder.ActionUrl ?? string.Empty,
                },
            };

        var plan = SnoozeService.Resolve(store, reminder);
        var actions = new List<PopupActionItem>();
        foreach (var action in rawActions)
        {
            // Sınır dolduysa Ertele aksiyonu popup'ı kapatır ama ertelemez; hiç gösterilmez.
            if (plan.MaxReached && action.Kind == ReminderActionKind.Snooze) continue;
            CollectUnknown(action.Label);
            CollectUnknown(action.Target);
            CollectUnknown(action.Arguments);
            string label = PlaceholderEngine.Resolve(action.Label, ctx);
            if (string.IsNullOrWhiteSpace(label))
                label = DefaultActionLabel(action.Kind);
            actions.Add(new PopupActionItem
            {
                Kind = action.Kind,
                Label = label.Trim(),
                Target = PlaceholderEngine.Resolve(action.Target, ctx).Trim(),
                Arguments = PlaceholderEngine.Resolve(action.Arguments, ctx).Trim(),
                AccentColor = action.AccentColor ?? string.Empty,
                Icon = action.Icon ?? string.Empty,
                SnoozeSeconds = Math.Max(1, action.SnoozeSeconds),
            });
        }

        if (actions.Count == 0)
        {
            actions.Add(new PopupActionItem
            {
                Kind = ReminderActionKind.Close,
                Label = DefaultActionLabel(ReminderActionKind.Close),
            });
        }

        var snoozes = new List<PopupSnoozeItem>();
        foreach (var snooze in plan.Buttons)
        {
            string label = PlaceholderEngine.Resolve(snooze.Label, ctx);
            CollectUnknown(snooze.Label);
            snoozes.Add(new PopupSnoozeItem { Seconds = snooze.Seconds, Label = label });
        }

        return new ResolvedPopup
        {
            Config = config,
            Actions = actions,
            Snoozes = snoozes,
            UnknownPlaceholders = unknown,
            MaxSnoozeCount = plan.MaxCount,
            UseGlobalSnooze = plan.UseGlobal,
        };
    }

    public static string DefaultActionLabel(ReminderActionKind kind) => kind switch
    {
        ReminderActionKind.Url => Strings.Get("Action_DefaultUrl"),
        ReminderActionKind.Program => Strings.Get("Action_DefaultProgram"),
        ReminderActionKind.FileOrFolder => Strings.Get("Action_DefaultFile"),
        ReminderActionKind.Snooze => Strings.Get("SnoozeButtonDefault"),
        ReminderActionKind.CloseAll => Strings.Get("Action_DefaultCloseAll"),
        _ => Strings.Get("DefaultButtonText"),
    };

    /// <summary>Yalnızca görünüm katmanını çözer (içerik alanlarına dokunmaz).</summary>
    public static PopupConfig ResolveAppearance(PopupConfig global, Guid? presetId,
        AppearanceOverride? appearanceOverride, bool useGlobalColorsWithTheme,
        IReadOnlyList<ThemePreset>? presets)
    {
        global ??= new PopupConfig();
        PopupConfig baseConfig = global;
        if (presetId.HasValue && presets != null)
        {
            var preset = presets.FirstOrDefault(p => p != null && p.Id == presetId.Value);
            if (preset?.Config != null) baseConfig = preset.Config;
        }
        return ResolveAppearanceFromBase(global, baseConfig, appearanceOverride, useGlobalColorsWithTheme);
    }

    /// <summary>
    /// Belirli bir taban görünümden (preset anlık görüntüsü veya global config) çözer.
    /// Preset güncelleme/silme akışlarında eski anlık görüntüyü çözmek için de kullanılır.
    /// </summary>
    public static PopupConfig ResolveAppearanceFromBase(PopupConfig global, PopupConfig baseConfig,
        AppearanceOverride? appearanceOverride, bool useGlobalColorsWithTheme)
    {
        global ??= new PopupConfig();
        baseConfig ??= global;

        var result = baseConfig.Clone();
        ThemeCatalog.NormalizeConfig(result);
        var ov = appearanceOverride;

        // 1) Tema override'ı (renkler aşağıda ele alınır)
        if (ov?.Theme != null)
        {
            var definition = ThemeCatalog.Find(ov.Theme);
            if (definition != null) result.Theme = definition.Id;
        }

        // 2) Renk dışı yerel override'lar
        if (ov != null)
        {
            if (ov.Radius.HasValue) result.Radius = ov.Radius.Value;
            if (ov.Width.HasValue) result.Width = ov.Width.Value;
            if (ov.Height.HasValue) result.Height = ov.Height.Value;
            if (ov.FontSizeTitle.HasValue) result.FontSizeTitle = ov.FontSizeTitle.Value;
            if (ov.FontSizeName.HasValue) result.FontSizeName = ov.FontSizeName.Value;
            if (ov.FontSizeMessage.HasValue) result.FontSizeMessage = ov.FontSizeMessage.Value;
            if (ov.FontSizeButton.HasValue) result.FontSizeButton = ov.FontSizeButton.Value;
            if (ov.DisplaySeconds.HasValue) result.DisplaySeconds = ov.DisplaySeconds.Value;
            if (ov.AnimationSpeed.HasValue) result.AnimationSpeed = ov.AnimationSpeed.Value;
            if (ov.Position != null) result.Position = ov.Position;
            if (ov.Opacity.HasValue) result.Opacity = ov.Opacity.Value;
            if (ov.PlaySound.HasValue) result.PlaySound = ov.PlaySound.Value;
            if (ov.SoundPath != null) result.SoundPath = ov.SoundPath;
            if (ov.AvatarImagePath != null) result.AvatarImagePath = ov.AvatarImagePath;
            if (ov.MsnLogoPath != null) result.MsnLogoPath = ov.MsnLogoPath;
        }

        // 3) Tema-renk etkileşimi:
        //    - "global renkleri kullan" açıksa tema paleti yerine global renkler kullanılır.
        //    - Tema override'ı seçili ve bayrak kapalıysa seçilen temanın paleti uygulanır.
        //    - Aksi halde taban anlık görüntüsünün renkleri korunur.
        bool hasThemeOverride = ov?.Theme != null && ThemeCatalog.Find(ov.Theme) != null;
        if (useGlobalColorsWithTheme)
            CopyColors(global, result);
        else if (hasThemeOverride)
            ThemeCatalog.ApplyDefaults(result);

        // 4) Yerel renk override'ları her durumda en son sözü söyler.
        if (ov != null)
        {
            if (ov.ColorPrimary != null) result.ColorPrimary = ov.ColorPrimary;
            if (ov.ColorSecondary != null) result.ColorSecondary = ov.ColorSecondary;
            if (ov.ColorAccent != null) result.ColorAccent = ov.ColorAccent;
            if (ov.ColorText != null) result.ColorText = ov.ColorText;
            if (ov.ColorMessage != null) result.ColorMessage = ov.ColorMessage;
            if (ov.ColorBorder != null) result.ColorBorder = ov.ColorBorder;
        }

        // Yerel override'lar da (elle düzenlenmiş/içe aktarılmış dosyalardan) güvenli aralıkta kalsın.
        ThemeCatalog.NormalizeConfig(result);
        result.Language = Strings.NormalizeLanguageCode(global.Language);
        return result;
    }

    /// <summary>Hatırlatıcı içeriğini (başlık, isim, mesaj, buton etiketi) en son uygular.</summary>
    public static void ApplyContent(PopupConfig config, Reminder reminder)
    {
        config.Title = string.IsNullOrWhiteSpace(reminder.Title)
            ? Strings.Get("DefaultReminderTitle")
            : reminder.Title;
        config.Name = reminder.Name ?? string.Empty;
        config.Message = reminder.Message ?? string.Empty;
        string firstLabel = reminder.Actions?.FirstOrDefault(a => a != null && !string.IsNullOrWhiteSpace(a.Label))?.Label
            ?? reminder.ButtonText;
        config.ButtonText = string.IsNullOrWhiteSpace(firstLabel)
            ? Strings.Get("DefaultButtonText")
            : firstLabel;
    }

    /// <summary>Görünüm alanlarının tamamen bağımsız bir anlık görüntüsünü alır (preset kaydı için).</summary>
    public static PopupConfig CreateAppearanceSnapshot(PopupConfig config)
    {
        var clone = (config ?? new PopupConfig()).Clone();
        ThemeCatalog.NormalizeConfig(clone);
        return clone;
    }

    private static void CopyColors(PopupConfig source, PopupConfig target)
    {
        target.ColorPrimary = source.ColorPrimary;
        target.ColorSecondary = source.ColorSecondary;
        target.ColorAccent = source.ColorAccent;
        target.ColorText = source.ColorText;
        target.ColorMessage = source.ColorMessage;
        target.ColorBorder = source.ColorBorder;
    }
}
