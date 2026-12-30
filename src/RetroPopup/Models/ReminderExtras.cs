using System.Text.Json.Serialization;

namespace RetroPopup.Models;

/// <summary>Hatırlatıcıya özel erteleme bloğu. UseGlobal açıkken genel ayarlar kullanılır.</summary>
public sealed class SnoozeSettings
{
    public bool UseGlobal { get; set; } = true;

    /// <summary>Özel ayarlarda gösterilecek erteleme butonu sayısı (0, 1 veya 2).</summary>
    public int ButtonCount { get; set; } = 1;

    public int DurationSeconds { get; set; } = 300;
    public int Duration2Seconds { get; set; } = 3600;

    public string Label { get; set; } = string.Empty;
    public string Label2 { get; set; } = string.Empty;

    /// <summary>Maksimum erteleme sayısı; 0 = sınırsız.</summary>
    public int MaxCount { get; set; } = 0;

    public SnoozeSettings Clone() => (SnoozeSettings)MemberwiseClone();
}

public enum ReminderActionKind
{
    Url = 0,
    Program = 1,
    FileOrFolder = 2,
    Close = 3,
    Snooze = 4,
    CloseAll = 5,
}

/// <summary>Popup üzerindeki tek bir aksiyon butonu.</summary>
public sealed class ReminderAction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public ReminderActionKind Kind { get; set; } = ReminderActionKind.Url;

    public string Label { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;

    public string AccentColor { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;

    /// <summary>Sistem Ertele aksiyonunun süresi (saniye).</summary>
    public int SnoozeSeconds { get; set; } = 300;

    public ReminderAction Clone() => (ReminderAction)MemberwiseClone();
}

/// <summary>Kullanıcı tanımlı etiket/kategori.</summary>
public sealed class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#0078C7";
    public string Icon { get; set; } = string.Empty;

    public Tag Clone() => (Tag)MemberwiseClone();
}

/// <summary>Popup'a gönderilen, yer tutucuları çözülmüş aksiyon.</summary>
public sealed class PopupActionItem
{
    public ReminderActionKind Kind { get; set; } = ReminderActionKind.Close;
    public string Label { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public string AccentColor { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public int SnoozeSeconds { get; set; } = 300;

    public PopupActionItem Clone() => (PopupActionItem)MemberwiseClone();
}

/// <summary>Popup'ta gösterilecek, etiketi hazır erteleme butonu.</summary>
public sealed class PopupSnoozeItem
{
    public int Seconds { get; set; } = 300;
    public string Label { get; set; } = string.Empty;

    public PopupSnoozeItem Clone() => (PopupSnoozeItem)MemberwiseClone();
}

/// <summary>Gerçek popup, test popup'ı ve canlı önizlemenin ortak kullandığı çözüm çıktısı.</summary>
public sealed class ResolvedPopup
{
    public PopupConfig Config { get; init; } = new();
    public List<PopupActionItem> Actions { get; init; } = new();
    public List<PopupSnoozeItem> Snoozes { get; init; } = new();
    public List<string> UnknownPlaceholders { get; init; } = new();
    public int MaxSnoozeCount { get; init; }
    public bool UseGlobalSnooze { get; init; } = true;
}
