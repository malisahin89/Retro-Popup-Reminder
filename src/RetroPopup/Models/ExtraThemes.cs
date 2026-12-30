using System;
using System.Collections.Generic;
using System.Linq;

namespace RetroPopup.Models;

public enum XOverlay { None, Scanlines, Grid, Dots, Diagonal, Horizon, Stars, Rain, Checker, Lined, Noise, Blobs, Pinstripes, Vignette, ScanVignette, TopStripe }
public enum XTitleBar { None, Solid, Gradient }
public enum XBorder { Thin, Thick, Double, Bevel, Corners, Glow, Pixel, Hard, Dialog, Ornate }
public enum XButton { Flat, Rounded, Pill, Bevel, Skew, Notched, Framed, Outline, Neon, Glossy, Pixel, Hard, Glass, Plain, Chunky }
public enum XDecor { None, Winamp, Visor }
public enum XChrome { Default, ClassicMac, Aqua, Amiga }

/// <summary>Veri odaklı ek temaların çizim tarifi. Renkler ThemeDefinition'dan (ve kullanıcı özelleştirmesinden) gelir.</summary>
public sealed class ExtraStyle
{
    public XOverlay Overlay { get; init; } = XOverlay.None;
    public XTitleBar TitleBar { get; init; } = XTitleBar.None;
    public XBorder Border { get; init; } = XBorder.Thin;
    public XButton Button { get; init; } = XButton.Rounded;
    public XChrome Chrome { get; init; } = XChrome.Default;
    public XDecor Decor { get; init; } = XDecor.None;
    public string[] Fonts { get; init; } = Array.Empty<string>();
    public bool Sharp { get; init; }
    public int Lift { get; init; } = 10;
    public float Shade { get; init; } = 0.3f;
    public string? GradEnd { get; init; }
    public float Angle { get; init; } = 90f;
    public string? TitleEnd { get; init; }
    public string? ButtonText { get; init; }
    public bool Shadow { get; init; }
}

/// <summary>Valorant'tan Brutalist'e kadar veri tabanlı ek temalar. Hiçbir logo veya telifli yazı tipi kullanılmaz.</summary>
public static class ExtraThemes
{
    private static readonly List<ThemeDefinition> _defs = new();
    private static readonly Dictionary<string, ExtraStyle> _styles = new(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<ThemeDefinition> Definitions { get; }

    public static ExtraStyle? Find(string? id) =>
        id != null && _styles.TryGetValue(id.Trim(), out var s) ? s : null;

    private static void Add(string id, string pri, string sec, string acc, string text, string msg, string border,
        int? radius, ExtraStyle style)
    {
        string key = "ThemeName_" + new string(id.Where(char.IsLetterOrDigit).ToArray());
        _defs.Add(new ThemeDefinition
        {
            Id = id, DisplayNameKey = key,
            ColorPrimary = pri, ColorSecondary = sec, ColorAccent = acc,
            ColorText = text, ColorMessage = msg, ColorBorder = border, MaxRadius = radius,
        });
        _styles[id] = style;
    }

    static ExtraThemes()
    {
        string[] bahn = { "Bahnschrift", "Segoe UI Semibold", "Segoe UI" };
        string[] serif = { "Palatino Linotype", "Georgia", "Times New Roman" };
        string[] mono = { "Consolas", "Courier New" };
        string[] tahoma = { "Tahoma", "Segoe UI" };

        // ===== OYUN =====
        Add("Valorant", "#FF4655", "#0F1923", "#FF4655", "#ECE8E1", "#9AA7B2", "#FF4655", 0,
            new() { Overlay = XOverlay.Diagonal, Border = XBorder.Corners, Button = XButton.Notched, Fonts = bahn, Sharp = true, Lift = 14, ButtonText = "#0F1923" });
        Add("League of Legends", "#C8AA6E", "#0A1428", "#1E3A5F", "#F0E6D2", "#A09B8C", "#C8AA6E", 2,
            new() { Overlay = XOverlay.Vignette, Border = XBorder.Double, Button = XButton.Framed, Fonts = serif, Lift = 16, ButtonText = "#F0E6D2" });
        Add("Among Us", "#C51111", "#1D1F3A", "#50EF39", "#FFFFFF", "#C9D1F0", "#7A83B8", 18,
            new() { Decor = XDecor.Visor, Overlay = XOverlay.Stars, Border = XBorder.Thick, Button = XButton.Chunky, Fonts = new[] { "Segoe UI Black", "Segoe UI Semibold" }, ButtonText = "#0B1A08", Shadow = true });
        Add("Roblox", "#00A2FF", "#232527", "#FFFFFF", "#FFFFFF", "#BDBEBE", "#3B3D40", 10,
            new() { Border = XBorder.Thin, Button = XButton.Rounded, Fonts = new[] { "Segoe UI Semibold", "Segoe UI" }, Lift = 0, Shade = 0f });
        Add("Zelda", "#C8A84E", "#14181C", "#2C333B", "#F4EBD0", "#D8CFB4", "#C8A84E", 6,
            new() { Overlay = XOverlay.Vignette, Border = XBorder.Ornate, Button = XButton.Framed, Fonts = serif, Lift = 6, ButtonText = "#F4EBD0" });
        Add("Pokemon", "#CC0000", "#F8F8F8", "#FFFFFF", "#222222", "#444444", "#222222", 14,
            new() { TitleBar = XTitleBar.Solid, Border = XBorder.Dialog, Button = XButton.Plain, Fonts = mono, Lift = 0, Shade = 0f });
        Add("Elden Ring", "#D4B46A", "#0B0B0B", "#3A3322", "#E8DCB8", "#A89A78", "#8A7340", 0,
            new() { Overlay = XOverlay.Vignette, Border = XBorder.Double, Button = XButton.Framed, Fonts = serif, Sharp = true, Lift = 14, ButtonText = "#E8DCB8" });
        Add("Cyberpunk", "#FCEE0A", "#0B0E14", "#FCEE0A", "#F5F5F5", "#5FE7F2", "#FCEE0A", 0,
            new() { Overlay = XOverlay.Scanlines, Border = XBorder.Corners, Button = XButton.Notched, Fonts = bahn, Sharp = true, Lift = 10, ButtonText = "#0B0E14" });
        Add("GTA", "#72CC72", "#101010", "#F0F0F0", "#FFFFFF", "#C8C8C8", "#000000", 0,
            new() { Overlay = XOverlay.TopStripe, Border = XBorder.Thin, Button = XButton.Flat, Fonts = bahn, Sharp = true, Lift = 4 });

        // ===== RETRO / SİSTEM =====
        Add("Windows 98", "#000080", "#C0C0C0", "#C0C0C0", "#000000", "#202020", "#404040", 0,
            new() { TitleBar = XTitleBar.Gradient, TitleEnd = "#1084D0", Border = XBorder.Bevel, Button = XButton.Bevel, Fonts = tahoma, Sharp = true, Lift = 0, Shade = 0f, ButtonText = "#000000" });
        Add("Windows ME", "#0A246A", "#D4D0C8", "#D4D0C8", "#000000", "#202020", "#404040", 0,
            new() { TitleBar = XTitleBar.Gradient, TitleEnd = "#A6CAF0", Border = XBorder.Bevel, Button = XButton.Bevel, Fonts = tahoma, Sharp = true, Lift = 0, Shade = 0f, ButtonText = "#000000" });
        Add("macOS Aqua", "#DADADA", "#ECECEC", "#3B8EEA", "#222222", "#555555", "#8A8A8A", 8,
            new() { Chrome = XChrome.Aqua, TitleBar = XTitleBar.Gradient, TitleEnd = "#A8A8A8", Overlay = XOverlay.Pinstripes, Border = XBorder.Thin, Button = XButton.Glossy, Fonts = new[] { "Segoe UI", "Tahoma" }, Lift = 4, Shade = 0.04f, ButtonText = "#FFFFFF" });
        Add("Classic Mac", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#000000", "#222222", "#000000", 0,
            new() { Chrome = XChrome.ClassicMac, TitleBar = XTitleBar.Solid, Overlay = XOverlay.Dots, Border = XBorder.Thick, Button = XButton.Plain, Fonts = new[] { "Segoe UI", "Tahoma" }, Sharp = true, Lift = 0, Shade = 0f, ButtonText = "#000000" });
        Add("Amiga", "#FFFFFF", "#0055AA", "#FF8800", "#FFFFFF", "#DDEEFF", "#FFFFFF", 0,
            new() { Chrome = XChrome.Amiga, TitleBar = XTitleBar.Solid, Border = XBorder.Pixel, Button = XButton.Pixel, Fonts = new[] { "Consolas", "Courier New" }, Sharp = true, Lift = 0, Shade = 0f, ButtonText = "#000000" });
        Add("ICQ", "#0A246A", "#D4D0C8", "#2E8B2A", "#111111", "#333333", "#404040", 0,
            new() { TitleBar = XTitleBar.Gradient, TitleEnd = "#3A6EA5", Border = XBorder.Bevel, Button = XButton.Bevel, Fonts = tahoma, Sharp = true, Lift = 0, Shade = 0f });
        Add("Winamp", "#3A3A4E", "#232334", "#3A3A4E", "#00E000", "#00B000", "#6A6A80", 0,
            new() { Decor = XDecor.Winamp, TitleBar = XTitleBar.Gradient, TitleEnd = "#14141E", Overlay = XOverlay.Scanlines, Border = XBorder.Bevel, Button = XButton.Bevel, Fonts = mono, Sharp = true, Lift = 6, ButtonText = "#00E000" });
        Add("Game Boy", "#0F380F", "#9BBC0F", "#306230", "#0F380F", "#306230", "#0F380F", 0,
            new() { Overlay = XOverlay.Dots, Border = XBorder.Pixel, Button = XButton.Pixel, Fonts = mono, Sharp = true, Lift = 0, Shade = 0.05f, ButtonText = "#9BBC0F" });
        Add("NES", "#D82800", "#2C2C2C", "#D82800", "#FFFFFF", "#BCBCBC", "#000000", 0,
            new() { TitleBar = XTitleBar.Solid, Border = XBorder.Pixel, Button = XButton.Pixel, Fonts = mono, Sharp = true, Lift = 8, ButtonText = "#FFFFFF" });

        // ===== STİL =====
        Add("Vaporwave", "#FF71CE", "#3B1C6E", "#01CDFE", "#FFFFFF", "#E9D8FF", "#05FFA1", 4,
            new() { Overlay = XOverlay.Grid, Border = XBorder.Double, Button = XButton.Skew, Fonts = new[] { "Segoe UI Semibold", "Segoe UI" }, GradEnd = "#FF71CE", Shade = 0.4f, Lift = 20, Shadow = true, ButtonText = "#2A1050" });
        Add("Synthwave", "#FF2A6D", "#1A0B2E", "#05D9E8", "#FFFFFF", "#D1F7FF", "#FF2A6D", 4,
            new() { Overlay = XOverlay.Horizon, Border = XBorder.Glow, Button = XButton.Neon, Fonts = new[] { "Segoe UI Semibold", "Segoe UI" }, Lift = 16, Shadow = true, ButtonText = "#FFFFFF" });
        Add("Paper", "#D9534F", "#FBF8EF", "#3A6EA5", "#1F2A44", "#44506B", "#C9C2AE", 4,
            new() { Overlay = XOverlay.Lined, Border = XBorder.Thin, Button = XButton.Rounded, Fonts = new[] { "Segoe Print", "Comic Sans MS", "Segoe UI" }, Lift = 0, Shade = 0.04f, ButtonText = "#FFFFFF" });
        Add("Blueprint", "#FFFFFF", "#0F4C81", "#FFFFFF", "#FFFFFF", "#CFE3F5", "#FFFFFF", 0,
            new() { Overlay = XOverlay.Grid, Border = XBorder.Double, Button = XButton.Outline, Fonts = mono, Sharp = true, Lift = 8, Shade = 0.2f, ButtonText = "#FFFFFF" });
        Add("Matrix", "#00FF41", "#000000", "#00FF41", "#00FF41", "#00B82E", "#00FF41", 0,
            new() { Overlay = XOverlay.Rain, Border = XBorder.Thin, Button = XButton.Outline, Fonts = mono, Sharp = true, Lift = 0, Shade = 0f, ButtonText = "#00FF41" });
        Add("Retro CRT", "#FFB000", "#1B1B16", "#FFB000", "#FFB000", "#CC8A00", "#3A3A30", 24,
            new() { Overlay = XOverlay.ScanVignette, Border = XBorder.Thick, Button = XButton.Outline, Fonts = mono, Lift = 6, ButtonText = "#FFB000" });
        Add("Pastel", "#FFB3D1", "#FFF1F7", "#B5A8FF", "#5A4A6A", "#86789A", "#FFC8E0", 26,
            new() { Overlay = XOverlay.Blobs, Border = XBorder.Thick, Button = XButton.Pill, Fonts = new[] { "Segoe UI", "Tahoma" }, Lift = 0, Shade = 0.03f, ButtonText = "#FFFFFF" });
        Add("Glassmorphism", "#FFFFFF", "#5B6EE1", "#FFFFFF", "#FFFFFF", "#EEF0FF", "#FFFFFF", 22,
            new() { Overlay = XOverlay.Blobs, Border = XBorder.Thin, Button = XButton.Glass, Fonts = new[] { "Segoe UI Semibold", "Segoe UI" }, Lift = 24, GradEnd = "#B44FD6", Shade = 0.5f, Angle = 45f, Shadow = true, ButtonText = "#FFFFFF" });
        Add("Brutalist", "#FFE500", "#FFFFFF", "#FF4D4D", "#000000", "#111111", "#000000", 0,
            new() { TitleBar = XTitleBar.Solid, Border = XBorder.Hard, Button = XButton.Hard, Fonts = new[] { "Arial Black", "Impact", "Segoe UI Black" }, Sharp = true, Lift = 0, Shade = 0f, ButtonText = "#000000" });

        Definitions = _defs.ToArray();
    }
}
