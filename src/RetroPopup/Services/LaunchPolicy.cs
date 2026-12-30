using System.IO;

namespace RetroPopup.Services;

/// <summary>
/// Popup aksiyonlarının açacağı hedefler için onay kuralı. Hatırlatıcılar dosyadan içe
/// aktarılabildiği için yalnızca zararsız olduğu bilinen hedefler sormadan açılır.
/// </summary>
public static class LaunchPolicy
{
    // İzin listesi: yasak listesi .lnk, .hta, .scf gibi türleri kaçırabilir.
    private static readonly HashSet<string> SafeExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".log", ".md", ".csv", ".json", ".pdf",
        ".docx", ".xlsx", ".pptx", ".odt", ".ods", ".odp",
        ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".tif", ".tiff", ".ico", ".heic",
        ".mp3", ".wav", ".ogg", ".flac", ".m4a", ".wma",
        ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm",
    };

    /// <summary>http, https ve mailto dışındaki her adres (file:, özel şemalar, yerel yollar) onay ister.</summary>
    public static bool UrlNeedsConfirmation(string? target)
    {
        string url = (target ?? string.Empty).Trim();
        // Tırnak, adresi işleyen programa fazladan komut satırı argümanı sokabilir.
        if (url.Contains('"')) return true;
        if (!Uri.TryCreate(url, UriKind.Absolute, out _)) return true;

        return !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
               !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
               !url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Ağ veya aygıt yolu mu? Bu yollarda File.Exists bile sunucuya bağlanır;
    /// bu yüzden diske dokunmadan, yalnızca metinden karar verilir.
    /// </summary>
    public static bool IsNetworkPath(string? target)
    {
        string path = (target ?? string.Empty).Trim().Replace('/', '\\');
        return path.StartsWith(@"\\", StringComparison.Ordinal) ||
               path.StartsWith(@"\??\", StringComparison.Ordinal);
    }

    /// <summary>
    /// Ses ve resim yolları için: dosya yerelde var mı? Bu yollar içe aktarılan dosyadan
    /// gelebildiği ve onay sorulmadan açıldığı için ağ yolları hiç denenmez.
    /// </summary>
    public static bool LocalFileExists(string? path) => !IsNetworkPath(path) && File.Exists(path);

    /// <summary>
    /// Onay penceresinde gösterilecek metin. Satır sonu, yön değiştirme gibi görünmez
    /// karakterler ve uzun boşluklar gerçek hedefi gizleyemesin.
    /// </summary>
    public static string ForDisplay(string? text, int maxLength = 600)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in text ?? string.Empty)
        {
            bool blank = char.IsWhiteSpace(c) || char.IsControl(c) ||
                         char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format;
            if (!blank) sb.Append(c);
            else if (sb.Length > 0 && sb[^1] != ' ') sb.Append(' ');
        }

        string clean = sb.ToString().TrimEnd();
        if (clean.Length <= maxLength) return clean;

        // Uzantı ve son argümanlar görünsün diye ortadan kısaltılır.
        int half = maxLength / 2;
        return clean[..half] + " … " + clean[^half..];
    }

    /// <summary>Var olduğu bilinen yerel dosya için: uzantısı izin listesinde değilse onay gerekir.</summary>
    public static bool FileNeedsConfirmation(string? target)
    {
        string path = (target ?? string.Empty).Trim();
        if (IsNetworkPath(path)) return true;
        // Sürücü harfi dışındaki ':' alternatif veri akışıdır (ör. a.hta:x.txt).
        if (path.LastIndexOf(':') > 1) return true;
        return !SafeExtensions.Contains(Path.GetExtension(path));
    }
}
