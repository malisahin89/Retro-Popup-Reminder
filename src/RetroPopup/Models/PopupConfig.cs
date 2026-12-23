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
    /// Seçilen temaya göre varsayılan renk paletini uygular.
    /// </summary>
    public void ApplyThemeDefaults()
    {
        switch (Theme)
        {
            case "Windows XP":
                ColorPrimary = "#2E6AB8";
                ColorSecondary = "#DCEAF8";
                ColorAccent = "#FF9933";
                ColorText = "#FFFFFF";
                ColorMessage = "#2D3C5A";
                ColorBorder = "#1A4682";
                break;

            case "Windows Vista":
                ColorPrimary = "#3A6EA5";
                ColorSecondary = "#1E4F82";
                ColorAccent = "#8FD3FF";
                ColorText = "#FFFFFF";
                ColorMessage = "#E2F2FF";
                ColorBorder = "#2C5F93";
                break;

            case "Windows 7":
                ColorPrimary = "#4A90D6";
                ColorSecondary = "#2E6FB5";
                ColorAccent = "#9FD6FF";
                ColorText = "#FFFFFF";
                ColorMessage = "#E6F4FF";
                ColorBorder = "#2D6AA8";
                break;

            case "Windows 8":
                ColorPrimary = "#0078D7";
                ColorSecondary = "#1F1F1F";
                ColorAccent = "#00A4EF";
                ColorText = "#FFFFFF";
                ColorMessage = "#CCCCCC";
                ColorBorder = "#111111";
                break;

            case "Windows 10":
                ColorPrimary = "#0078D4";
                ColorSecondary = "#FAFBFD";
                ColorAccent = "#0078D4";
                ColorText = "#1C2026";
                ColorMessage = "#5C6470";
                ColorBorder = "#DEE0E6";
                break;

            case "Glass Aero":
                ColorPrimary = "#4A86B8";
                ColorSecondary = "#2A5E8F";
                ColorAccent = "#BFE6FF";
                ColorText = "#FFFFFF";
                ColorMessage = "#E0EAF6";
                ColorBorder = "#8FC7F0";
                break;

            case "Classic MSN":
            default:
                ColorPrimary = "#0F5FA8";
                ColorSecondary = "#083E78";
                ColorAccent = "#4FB3FF";
                ColorText = "#FFFFFF";
                ColorMessage = "#D4E8FF";
                ColorBorder = "#052B5A";
                break;
        }
    }
}
