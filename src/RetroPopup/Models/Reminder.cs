using RetroPopup.Properties;

namespace RetroPopup.Models;

public enum ScheduleKind
{
    /// <summary>Belirli bir tarih ve saatte bir kez.</summary>
    OneTime = 0,

    /// <summary>Seçili günlerde, bir veya daha fazla saatte.</summary>
    Daily = 1,

    /// <summary>Belirli dakika/saat aralıklarıyla, isteğe bağlı aktif saat aralığında.</summary>
    Interval = 2,
}

/// <summary>
/// Tek bir hatırlatıcı: popup içeriği + zamanlama kuralı + çalışma durumu.
/// Görünüm (tema, renk, boyut vb.) PopupConfig'ten gelir.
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

    /// <summary>Tek seferlik hatırlatıcı zamanı (yerel saat).</summary>
    public DateTime? OneTimeAt { get; set; }

    /// <summary>Günlük hatırlatıcı saatleri, "HH:mm" biçiminde.</summary>
    public List<string> Times { get; set; } = new() { "09:00" };

    /// <summary>Günlük hatırlatıcının çalışacağı günler. Boş liste = her gün.</summary>
    public List<DayOfWeek> Days { get; set; } = new();

    /// <summary>Aralıklı hatırlatıcıda iki tetikleme arasındaki süre (dakika).</summary>
    public int IntervalMinutes { get; set; } = 60;

    public bool UseActiveHours { get; set; }
    public string ActiveFrom { get; set; } = "09:00";
    public string ActiveTo { get; set; } = "18:00";

    /// <summary>Aralıklı hatırlatıcının başlangıç çapası; uygulama yeniden başlasa da sayaç sıfırlanmaz.</summary>
    public DateTime? Anchor { get; set; }

    // Durum
    /// <summary>En son tetiklendiği an. Bu andan önceki zamanlamalar kaçırılmış sayılmaz.</summary>
    public DateTime? LastTriggeredAt { get; set; }

    /// <summary>Ertelenmişse tekrar gösterileceği an.</summary>
    public DateTime? SnoozeUntil { get; set; }

    /// <summary>Tek seferlik hatırlatıcı gösterildi mi?</summary>
    public bool Completed { get; set; }
}
