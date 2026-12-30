using System.Text.Json.Serialization;
using RetroPopup.Properties;

namespace RetroPopup.Models;

/// <summary>
/// MSN retro popup'ta düzenlenebilen tüm ayarlar.
/// </summary>
public class PopupConfig
{
    // Dil ("tr", "en", ...)
    [JsonPropertyName("language")]
    public string Language { get; set; } = Strings.DefaultLanguageCode;

    // Metinler
    [JsonPropertyName("title")]
    public string Title { get; set; } = Strings.Get("PopupConfig_DefaultTitle");

    [JsonPropertyName("name")]
    public string Name { get; set; } = "Ayça_22";

    [JsonPropertyName("message")]
    public string Message { get; set; } = Strings.Get("PopupConfig_DefaultMessage");

    [JsonPropertyName("buttonText")]
    public string ButtonText { get; set; } = Strings.Get("PopupConfig_DefaultButtonText");

    // Resim yolları
    [JsonPropertyName("avatarImagePath")]
    public string AvatarImagePath { get; set; } = "default";

    [JsonPropertyName("msnLogoPath")]
    public string MsnLogoPath { get; set; } = string.Empty;

    // Renkler (hex string olarak saklanıyor)
    [JsonPropertyName("colorPrimary")]
    public string ColorPrimary { get; set; } = "#0066AE";

    [JsonPropertyName("colorSecondary")]
    public string ColorSecondary { get; set; } = "#004C8B";

    [JsonPropertyName("colorAccent")]
    public string ColorAccent { get; set; } = "#0078C7";

    [JsonPropertyName("colorText")]
    public string ColorText { get; set; } = "#FFFFFF";

    [JsonPropertyName("colorMessage")]
    public string ColorMessage { get; set; } = "#E1EEFA";

    [JsonPropertyName("colorBorder")]
    public string ColorBorder { get; set; } = "#003366";

    // Boyutlar
    [JsonPropertyName("radius")]
    public int Radius { get; set; } = 20;

    [JsonPropertyName("width")]
    public int Width { get; set; } = 448;

    [JsonPropertyName("height")]
    public int Height { get; set; } = 216;

    [JsonPropertyName("fontSizeTitle")]
    public float FontSizeTitle { get; set; } = 19f;

    [JsonPropertyName("fontSizeName")]
    public float FontSizeName { get; set; } = 22f;

    [JsonPropertyName("fontSizeMessage")]
    public float FontSizeMessage { get; set; } = 17f;

    [JsonPropertyName("fontSizeButton")]
    public float FontSizeButton { get; set; } = 16f;

    // Davranış
    [JsonPropertyName("displaySeconds")]
    public int DisplaySeconds { get; set; } = 6;

    [JsonPropertyName("animationSpeed")]
    public int AnimationSpeed { get; set; } = 18;

    [JsonPropertyName("position")]
    public string Position { get; set; } = "BottomRight"; // BottomRight, BottomLeft, TopRight, TopLeft

    [JsonPropertyName("playSound")]
    public bool PlaySound { get; set; } = true;

    [JsonPropertyName("soundPath")]
    public string SoundPath { get; set; } = string.Empty;

    [JsonPropertyName("opacity")]
    public float Opacity { get; set; } = 1.0f;

    [JsonPropertyName("theme")]
    public string Theme { get; set; } = "Classic MSN";

    /// <summary>
    /// Seçilen temaya göre varsayılan renk paletini katalogdan uygular.
    /// </summary>
    public void ApplyThemeDefaults() => ThemeCatalog.ApplyDefaults(this);

    /// <summary>Bu config'in bağımsız bir kopyasını döndürür (tüm alanlar ilkel/string).</summary>
    public PopupConfig Clone() => (PopupConfig)MemberwiseClone();
}
