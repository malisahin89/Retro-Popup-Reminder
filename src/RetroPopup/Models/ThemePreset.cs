namespace RetroPopup.Models;

/// <summary>Kullanıcı tanımlı tema/preset: ad + tam görünüm anlık görüntüsü.</summary>
public sealed class ThemePreset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public PopupConfig Config { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; }
}
