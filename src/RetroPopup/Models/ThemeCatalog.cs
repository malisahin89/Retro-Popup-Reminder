using System;
using System.Collections.Generic;
using System.Linq;
using RetroPopup.Properties;

namespace RetroPopup.Models;

/// <summary>Bir temanın kararlı kimliği, paleti ve davranış bayrakları.</summary>
public sealed class ThemeDefinition
{
    public string Id { get; init; } = ThemeCatalog.ClassicMsn;
    public string DisplayNameKey { get; init; } = "ThemeName_ClassicMsn";
    public string ColorPrimary { get; init; } = string.Empty;
    public string ColorSecondary { get; init; } = string.Empty;
    public string ColorAccent { get; init; } = string.Empty;
    public string ColorText { get; init; } = string.Empty;
    public string ColorMessage { get; init; } = string.Empty;
    public string ColorBorder { get; init; } = string.Empty;
    public bool UsesBlur { get; init; }
    /// <summary>Renderer'ın köşe yarıçapını bu ölçekte sınırlaması gerekiyorsa üst sınır; yoksa null.</summary>
    public int? MaxRadius { get; init; }
}

/// <summary>
/// Tema adlarının, varsayılan paletlerinin ve davranış bayraklarının tek doğruluk kaynağı.
/// </summary>
public static class ThemeCatalog
{
    public const string ClassicMsn = "Classic MSN";
    public const string WindowsXp = "Windows XP";
    public const string WindowsVista = "Windows Vista";
    public const string Windows7 = "Windows 7";
    public const string Windows8 = "Windows 8";
    public const string Windows10 = "Windows 10";
    public const string GlassAero = "Glass Aero";
    public const string Windows95 = "Windows 95";
    public const string Windows11 = "Windows 11";
    public const string Dark = "Dark";
    public const string Terminal = "Terminal";
    public const string Neon = "Neon";
    public const string StickyNote = "Sticky Note";
    public const string Pixel = "Pixel";
    public const string Sunset = "Sunset";
    public const string Minecraft = "Minecraft";
    public const string Cs2 = "CS2";
    public const string Pubg = "PUBG";
    public const string Dota2 = "Dota 2";
    public const string Metin2 = "Metin2";
    public const string Fortnite = "Fortnite";

    public const string DefaultThemeId = ClassicMsn;

    public static readonly IReadOnlyList<ThemeDefinition> Themes = new[]
    {
        new ThemeDefinition
        {
            Id = ClassicMsn, DisplayNameKey = "ThemeName_ClassicMsn",
            ColorPrimary = "#0F5FA8", ColorSecondary = "#083E78", ColorAccent = "#4FB3FF",
            ColorText = "#FFFFFF", ColorMessage = "#D4E8FF", ColorBorder = "#052B5A",
        },
        new ThemeDefinition
        {
            Id = WindowsXp, DisplayNameKey = "ThemeName_WindowsXp",
            ColorPrimary = "#2E6AB8", ColorSecondary = "#DCEAF8", ColorAccent = "#FF9933",
            ColorText = "#FFFFFF", ColorMessage = "#2D3C5A", ColorBorder = "#1A4682",
            MaxRadius = 12,
        },
        new ThemeDefinition
        {
            Id = WindowsVista, DisplayNameKey = "ThemeName_WindowsVista",
            ColorPrimary = "#3A6EA5", ColorSecondary = "#1E4F82", ColorAccent = "#8FD3FF",
            ColorText = "#FFFFFF", ColorMessage = "#E2F2FF", ColorBorder = "#2C5F93",
            UsesBlur = true,
        },
        new ThemeDefinition
        {
            Id = Windows7, DisplayNameKey = "ThemeName_Windows7",
            ColorPrimary = "#4A90D6", ColorSecondary = "#2E6FB5", ColorAccent = "#9FD6FF",
            ColorText = "#FFFFFF", ColorMessage = "#E6F4FF", ColorBorder = "#2D6AA8",
            UsesBlur = true,
        },
        new ThemeDefinition
        {
            Id = Windows8, DisplayNameKey = "ThemeName_Windows8",
            ColorPrimary = "#0078D7", ColorSecondary = "#1F1F1F", ColorAccent = "#00A4EF",
            ColorText = "#FFFFFF", ColorMessage = "#CCCCCC", ColorBorder = "#111111",
            MaxRadius = 3,
        },
        new ThemeDefinition
        {
            Id = Windows10, DisplayNameKey = "ThemeName_Windows10",
            ColorPrimary = "#0078D4", ColorSecondary = "#FAFBFD", ColorAccent = "#0078D4",
            ColorText = "#1C2026", ColorMessage = "#5C6470", ColorBorder = "#DEE0E6",
            MaxRadius = 14,
        },
        new ThemeDefinition
        {
            Id = GlassAero, DisplayNameKey = "ThemeName_GlassAero",
            ColorPrimary = "#4A86B8", ColorSecondary = "#2A5E8F", ColorAccent = "#BFE6FF",
            ColorText = "#FFFFFF", ColorMessage = "#E0EAF6", ColorBorder = "#8FC7F0",
            UsesBlur = true,
        },
        new ThemeDefinition
        {
            Id = Windows95, DisplayNameKey = "ThemeName_Windows95",
            ColorPrimary = "#000080", ColorSecondary = "#C0C0C0", ColorAccent = "#000080",
            ColorText = "#FFFFFF", ColorMessage = "#000000", ColorBorder = "#404040",
            MaxRadius = 0,
        },
        new ThemeDefinition
        {
            Id = Windows11, DisplayNameKey = "ThemeName_Windows11",
            ColorPrimary = "#0067C0", ColorSecondary = "#F3F3F3", ColorAccent = "#0067C0",
            ColorText = "#1A1A1A", ColorMessage = "#5F5F5F", ColorBorder = "#E0E0E0",
            MaxRadius = 12,
        },
        new ThemeDefinition
        {
            Id = Dark, DisplayNameKey = "ThemeName_Dark",
            ColorPrimary = "#3B82F6", ColorSecondary = "#202124", ColorAccent = "#4C9AFF",
            ColorText = "#F1F3F4", ColorMessage = "#A8AEB5", ColorBorder = "#3C4043",
            MaxRadius = 14,
        },
        new ThemeDefinition
        {
            Id = Terminal, DisplayNameKey = "ThemeName_Terminal",
            ColorPrimary = "#00FF66", ColorSecondary = "#050A05", ColorAccent = "#00FF66",
            ColorText = "#33FF77", ColorMessage = "#1FBF55", ColorBorder = "#00FF66",
            MaxRadius = 0,
        },
        new ThemeDefinition
        {
            Id = Neon, DisplayNameKey = "ThemeName_Neon",
            ColorPrimary = "#FF2BD6", ColorSecondary = "#140A2A", ColorAccent = "#00F0FF",
            ColorText = "#FFFFFF", ColorMessage = "#C9B8FF", ColorBorder = "#00F0FF",
            MaxRadius = 16,
        },
        new ThemeDefinition
        {
            Id = StickyNote, DisplayNameKey = "ThemeName_StickyNote",
            ColorPrimary = "#F2C94C", ColorSecondary = "#FFF3A8", ColorAccent = "#E0A800",
            ColorText = "#3A3000", ColorMessage = "#4A4220", ColorBorder = "#D4B106",
            MaxRadius = 2,
        },
        new ThemeDefinition
        {
            Id = Pixel, DisplayNameKey = "ThemeName_Pixel",
            ColorPrimary = "#E94560", ColorSecondary = "#1A1A2E", ColorAccent = "#F9C74F",
            ColorText = "#FFFFFF", ColorMessage = "#C8D6E5", ColorBorder = "#FFFFFF",
            MaxRadius = 0,
        },
        new ThemeDefinition
        {
            Id = Sunset, DisplayNameKey = "ThemeName_Sunset",
            ColorPrimary = "#FF7A59", ColorSecondary = "#7B2FF7", ColorAccent = "#FFD166",
            ColorText = "#FFFFFF", ColorMessage = "#FFE9F3", ColorBorder = "#FF9E80",
            MaxRadius = 22,
        },
        new ThemeDefinition
        {
            Id = Minecraft, DisplayNameKey = "ThemeName_Minecraft",
            ColorPrimary = "#5B8731", ColorSecondary = "#7A5230", ColorAccent = "#8B8B8B",
            ColorText = "#FFFFFF", ColorMessage = "#F0E6C8", ColorBorder = "#1F1F1F",
            MaxRadius = 0,
        },
        new ThemeDefinition
        {
            Id = Cs2, DisplayNameKey = "ThemeName_Cs2",
            ColorPrimary = "#F0A13B", ColorSecondary = "#1B2026", ColorAccent = "#F0A13B",
            ColorText = "#FFFFFF", ColorMessage = "#AEB6BF", ColorBorder = "#F0A13B",
            MaxRadius = 2,
        },
        new ThemeDefinition
        {
            Id = Pubg, DisplayNameKey = "ThemeName_Pubg",
            ColorPrimary = "#F2A900", ColorSecondary = "#3A432A", ColorAccent = "#F2A900",
            ColorText = "#F4F1E0", ColorMessage = "#CFCBA8", ColorBorder = "#1C2114",
            MaxRadius = 0,
        },
        new ThemeDefinition
        {
            Id = Dota2, DisplayNameKey = "ThemeName_Dota2",
            ColorPrimary = "#A32F2F", ColorSecondary = "#17171A", ColorAccent = "#C8A24A",
            ColorText = "#EAD9A8", ColorMessage = "#B8B0A0", ColorBorder = "#C8A24A",
            MaxRadius = 4,
        },
        new ThemeDefinition
        {
            Id = Metin2, DisplayNameKey = "ThemeName_Metin2",
            ColorPrimary = "#B8893B", ColorSecondary = "#3A2616", ColorAccent = "#8E2B1C",
            ColorText = "#F3E2B8", ColorMessage = "#D9C9A0", ColorBorder = "#B8893B",
            MaxRadius = 8,
        },
        new ThemeDefinition
        {
            Id = Fortnite, DisplayNameKey = "ThemeName_Fortnite",
            ColorPrimary = "#FFD400", ColorSecondary = "#2A1B6E", ColorAccent = "#00C2FF",
            ColorText = "#FFFFFF", ColorMessage = "#DCE6FF", ColorBorder = "#0B0A2A",
            MaxRadius = 2,
        },
    }.Concat(ExtraThemes.Definitions).ToArray();

    public static IReadOnlyList<string> ThemeIds { get; } = Themes.Select(t => t.Id).ToArray();

    public static ThemeDefinition? Find(string? themeId)
    {
        if (string.IsNullOrWhiteSpace(themeId)) return null;
        return Themes.FirstOrDefault(t => string.Equals(t.Id, themeId.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsValid(string? themeId) => Find(themeId) != null;

    /// <summary>Bilinen tema kimliğini kurallı yazımıyla döndürür; bilinmiyorsa varsayılan tema.</summary>
    public static string Normalize(string? themeId) => Find(themeId)?.Id ?? DefaultThemeId;

    public static bool ThemeUsesBlur(string? themeId) => Find(themeId)?.UsesBlur == true;

    public static int? MaxRadius(string? themeId) => Find(themeId)?.MaxRadius;

    public static string GetDisplayName(string? themeId)
    {
        var definition = Find(themeId) ?? Themes[0];
        return Strings.Get(definition.DisplayNameKey);
    }

    public static string[] GetDisplayNames() => Themes.Select(t => Strings.Get(t.DisplayNameKey)).ToArray();

    public static int IndexOf(string? themeId)
    {
        var normalized = Normalize(themeId);
        for (int i = 0; i < Themes.Count; i++)
        {
            if (string.Equals(Themes[i].Id, normalized, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return 0;
    }

    /// <summary>Temanın varsayılan renk paletini config'e uygular.</summary>
    public static void ApplyDefaults(PopupConfig config)
    {
        if (config == null) return;
        var definition = Find(config.Theme) ?? Themes[0];
        config.ColorPrimary = definition.ColorPrimary;
        config.ColorSecondary = definition.ColorSecondary;
        config.ColorAccent = definition.ColorAccent;
        config.ColorText = definition.ColorText;
        config.ColorMessage = definition.ColorMessage;
        config.ColorBorder = definition.ColorBorder;
    }

    /// <summary>
    /// Bilinmeyen tema kimliğini varsayılan temaya düşürür ve paletini uygular.
    /// Bilinen temada renkleri değiştirmez; yalnızca kimliğin yazımını kurallılaştırır.
    /// </summary>
    public static void NormalizeConfig(PopupConfig config)
    {
        if (config == null) return;
        // Bilinmeyen tema kimliği varsayılan temaya düşer; kullanıcının renkleri korunur.
        config.Theme = Normalize(config.Theme);

        // Elle düzenlenmiş, bozuk veya içe aktarılmış dosyalardan gelen değerler çizimi bozmasın
        // (sıfır/negatif yazı tipi, dev pencere vb.). Aralıklar ayarlar penceresiyle aynıdır.
        config.Radius = Math.Clamp(config.Radius, 0, 60);
        config.Width = Math.Clamp(config.Width, 320, 1920);
        config.Height = Math.Clamp(config.Height, 180, 1080);
        config.DisplaySeconds = Math.Clamp(config.DisplaySeconds, 0, 120);
        config.AnimationSpeed = Math.Clamp(config.AnimationSpeed, 1, 80);
        config.Opacity = ClampFinite(config.Opacity, 0.1f, 1.0f, 1.0f);
        config.FontSizeTitle = ClampFinite(config.FontSizeTitle, 8f, 48f, 19f);
        config.FontSizeName = ClampFinite(config.FontSizeName, 8f, 48f, 22f);
        config.FontSizeMessage = ClampFinite(config.FontSizeMessage, 8f, 48f, 17f);
        config.FontSizeButton = ClampFinite(config.FontSizeButton, 8f, 48f, 16f);
    }

    private static float ClampFinite(float value, float min, float max, float fallback) =>
        float.IsNaN(value) || float.IsInfinity(value) ? fallback : Math.Clamp(value, min, max);
}
