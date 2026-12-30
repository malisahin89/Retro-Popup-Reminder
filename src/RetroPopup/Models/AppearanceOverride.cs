using System.Text.Json.Serialization;

namespace RetroPopup.Models;

/// <summary>
/// Hatırlatıcıya özel görünüm override'ları. Null alan "devral" anlamına gelir;
/// dolu alanlar taban görünümün (global veya preset) üzerine yazılır.
/// </summary>
public sealed class AppearanceOverride
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Theme { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorPrimary { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorSecondary { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorAccent { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorText { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorMessage { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ColorBorder { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Radius { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Width { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Height { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? FontSizeTitle { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? FontSizeName { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? FontSizeMessage { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? FontSizeButton { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? DisplaySeconds { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? AnimationSpeed { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Position { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public float? Opacity { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? PlaySound { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SoundPath { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? AvatarImagePath { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MsnLogoPath { get; set; }

    public int CountLocalOverrides()
    {
        int count = 0;
        void Count(object? value)
        {
            if (value != null) count++;
        }

        Count(Theme);
        Count(ColorPrimary);
        Count(ColorSecondary);
        Count(ColorAccent);
        Count(ColorText);
        Count(ColorMessage);
        Count(ColorBorder);
        Count(Radius);
        Count(Width);
        Count(Height);
        Count(FontSizeTitle);
        Count(FontSizeName);
        Count(FontSizeMessage);
        Count(FontSizeButton);
        Count(DisplaySeconds);
        Count(AnimationSpeed);
        Count(Position);
        Count(Opacity);
        Count(PlaySound);
        Count(SoundPath);
        Count(AvatarImagePath);
        Count(MsnLogoPath);
        return count;
    }

    public bool HasLocalOverrides() => CountLocalOverrides() > 0;

    public void Clear()
    {
        Theme = null;
        ColorPrimary = null;
        ColorSecondary = null;
        ColorAccent = null;
        ColorText = null;
        ColorMessage = null;
        ColorBorder = null;
        Radius = null;
        Width = null;
        Height = null;
        FontSizeTitle = null;
        FontSizeName = null;
        FontSizeMessage = null;
        FontSizeButton = null;
        DisplaySeconds = null;
        AnimationSpeed = null;
        Position = null;
        Opacity = null;
        PlaySound = null;
        SoundPath = null;
        AvatarImagePath = null;
        MsnLogoPath = null;
    }

    public AppearanceOverride Clone() => (AppearanceOverride)MemberwiseClone();

    /// <summary>Verilen görünümün tamamını override olarak yakalar (tam anlık görüntü).</summary>
    public static AppearanceOverride FromConfig(PopupConfig config)
    {
        config ??= new PopupConfig();
        return new AppearanceOverride
        {
            Theme = ThemeCatalog.Normalize(config.Theme),
            ColorPrimary = config.ColorPrimary,
            ColorSecondary = config.ColorSecondary,
            ColorAccent = config.ColorAccent,
            ColorText = config.ColorText,
            ColorMessage = config.ColorMessage,
            ColorBorder = config.ColorBorder,
            Radius = config.Radius,
            Width = config.Width,
            Height = config.Height,
            FontSizeTitle = config.FontSizeTitle,
            FontSizeName = config.FontSizeName,
            FontSizeMessage = config.FontSizeMessage,
            FontSizeButton = config.FontSizeButton,
            DisplaySeconds = config.DisplaySeconds,
            AnimationSpeed = config.AnimationSpeed,
            Position = config.Position,
            Opacity = config.Opacity,
            PlaySound = config.PlaySound,
            SoundPath = config.SoundPath,
            AvatarImagePath = config.AvatarImagePath,
            MsnLogoPath = config.MsnLogoPath,
        };
    }
}
