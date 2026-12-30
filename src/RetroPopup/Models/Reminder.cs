using System.Text.Json.Serialization;
using RetroPopup.Properties;

namespace RetroPopup.Models;

public enum ScheduleKind
{
    /// <summary>Belirli bir tarih ve saatte bir kez.</summary>
    OneTime = 0,

    /// <summary>Seçili günlerde, bir veya daha fazla saatte.</summary>
    Daily = 1,

    /// <summary>Belirli saniye/dakika/saat aralıklarıyla, isteğe bağlı aktif saat aralığında.</summary>
    Interval = 2,

    /// <summary>Bir veya daha fazla kaynak hatırlatıcının olayından sonra gecikmeli tetiklenir.</summary>
    Chained = 3,
}

/// <summary>Çoklu kaynaklarda tetikleme kuralı.</summary>
public enum ChainSourceRule
{
    Any = 0,
    All = 1,
}

/// <summary>Zincir gecikme sayacının hangi popup yaşam döngüsü olayında başlayacağı.</summary>
public enum ChainCountFrom
{
    Opened = 0,
    Closed = 1,
    ActionInvoked = 2,
    SnoozeReopened = 3,
}

/// <summary>Popup'ın yaydığı yaşam döngüsü olayları.</summary>
public enum ChainEventKind
{
    Opened = 0,
    Closed = 1,
    AutoDismissed = 2,
    Snoozed = 3,
    ActionInvoked = 4,
    SnoozeReopened = 5,
}

/// <summary>Bir kaynak olayı sonucunda oluşmuş, vadesi beklenen zincir tetiklemesi.</summary>
public sealed class PendingTrigger
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime DueAt { get; set; }
    public Guid? SourceId { get; set; }
    public ChainEventKind Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Tek bir hatırlatıcı: popup içeriği + zamanlama kuralı + çalışma durumu.
/// Görünüm (tema, renk, boyut vb.) PopupConfig'ten gelir; hatırlatıcıya özel
/// görünüm ise preset ve AppearanceOverride alanlarıyla üzerine yazılır.
/// </summary>
public sealed class Reminder
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Popup içeriği
    public string Title { get; set; } = Strings.Get("DefaultReminderTitle");
    public string Name { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ButtonText { get; set; } = Strings.Get("DefaultButtonText");

    /// <summary>Popup'taki ana düğmeye basılınca açılacak adres (boşsa yalnızca kapanır).</summary>
    public string ActionUrl { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    // Zamanlama
    public ScheduleKind Kind { get; set; } = ScheduleKind.OneTime;

    /// <summary>Tek seferlik hatırlatıcı zamanı (yerel saat, saniye dahil).</summary>
    public DateTime? OneTimeAt { get; set; }

    /// <summary>Günlük hatırlatıcı saatleri, "HH:mm" veya "HH:mm:ss" biçiminde.</summary>
    public List<string> Times { get; set; } = new() { "09:00" };

    /// <summary>Günlük hatırlatıcının çalışacağı günler. Boş liste = her gün.</summary>
    public List<DayOfWeek> Days { get; set; } = new();

    /// <summary>Aralıklı hatırlatıcıda iki tetikleme arasındaki süre (dakika). Tam dakikaysa güncel tutulur.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int IntervalMinutes { get; set; } = 60;

    /// <summary>Aralıklı hatırlatıcıda iki tetikleme arasındaki süre (saniye, esas alan).</summary>
    public int IntervalSeconds { get; set; } = 0;

    public bool UseActiveHours { get; set; }
    public string ActiveFrom { get; set; } = "09:00";
    public string ActiveTo { get; set; } = "18:00";

    /// <summary>Aralıklı hatırlatıcının başlangıç çapası; uygulama yeniden başlasa da sayaç sıfırlanmaz.</summary>
    public DateTime? Anchor { get; set; }

    // Bağımlı / zincir hatırlatıcılar
    /// <summary>Bağımlı hatırlatıcının kaynak kimlikleri. Boşsa Chained geçersizdir.</summary>
    public List<Guid> Sources { get; set; } = new();

    public ChainSourceRule SourceRule { get; set; } = ChainSourceRule.Any;

    /// <summary>Kaynak olayından sonra tetiklemeye kalan gecikme (saniye).</summary>
    public int DelaySeconds { get; set; }

    public ChainCountFrom CountFrom { get; set; } = ChainCountFrom.Opened;

    /// <summary>Closed sayacında otomatik kapanışın da kapanış sayılıp sayılmayacağı.</summary>
    public bool CountAutoDismiss { get; set; } = true;

    /// <summary>All kuralı için mevcut turda tetiklenen kaynaklar ve olay zamanları (kalıcı).</summary>
    public Dictionary<Guid, DateTime> SatisfiedSources { get; set; } = new();

    /// <summary>Oluşmuş ve vadesi beklenen zincir tetiklemeleri (kalıcı).</summary>
    public List<PendingTrigger> PendingTriggers { get; set; } = new();

    // Durum
    /// <summary>En son tetiklendiği an. Bu andan önceki zamanlamalar kaçırılmış sayılmaz.</summary>
    public DateTime? LastTriggeredAt { get; set; }

    /// <summary>Ertelenmişse tekrar gösterileceği an.</summary>
    public DateTime? SnoozeUntil { get; set; }

    /// <summary>Tek seferlik hatırlatıcı gösterildi mi?</summary>
    public bool Completed { get; set; }

    /// <summary>Toplam tetiklenme sayısı.</summary>
    public int TriggerCount { get; set; }

    /// <summary>Bu tetikleme turundaki erteleme sayısı; yeni tetiklemede sıfırlanır.</summary>
    public int SnoozeCount { get; set; }

    // Görünüm (Faz 2)
    /// <summary>Bağlı olduğu özel tema/preset; boşsa global görünüm tabanı kullanılır.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? PresetId { get; set; }

    /// <summary>Hatırlatıcıya özel görünüm alanları; null/boşsa tabandan devralınır.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AppearanceOverride? AppearanceOverride { get; set; }

    /// <summary>Tema seçiliyken tema paleti yerine global renklerin kullanılıp kullanılmayacağı.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool UseGlobalColorsWithTheme { get; set; }

    // Ekstralar (Faz 3)
    /// <summary>Popup'ta gösterilecek çoklu aksiyon butonları. Eski ActionUrl/ButtonText ilk aksiyona dönüştürülür.</summary>
    public List<ReminderAction> Actions { get; set; } = new();

    /// <summary>Hatırlatıcıya özel erteleme bloğu (varsayılan: genel ayarları kullan).</summary>
    public SnoozeSettings Snooze { get; set; } = new();

    /// <summary>Atanmış etiket kimlikleri.</summary>
    public List<Guid> TagIds { get; set; } = new();
}
