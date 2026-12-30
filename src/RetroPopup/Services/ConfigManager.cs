using System.Text.Encodings.Web;
using System.Text.Json;

using RetroPopup.Models;

namespace RetroPopup.Services;

public static class ConfigManager
{
    /// <summary>
    /// Kullanıcı verilerinin tutulduğu klasör: %APPDATA%\RetroPopup
    /// </summary>
    public static string ConfigDirectory { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RetroPopup");

    private static readonly string ConfigPath =
        System.IO.Path.Combine(ConfigDirectory, "popup-config.json");

    // Eski sürümler config'i exe'nin yanına yazıyordu; ilk çalıştırmada oradan taşınır.
    private static readonly string LegacyConfigPath =
        System.IO.Path.Combine(AppContext.BaseDirectory, "popup-config.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static PopupConfig Load()
    {
        if (!System.IO.File.Exists(ConfigPath) && System.IO.File.Exists(LegacyConfigPath))
        {
            try
            {
                var legacyJson = System.IO.File.ReadAllText(LegacyConfigPath);
                var legacy = JsonSerializer.Deserialize<PopupConfig>(legacyJson, Options);
                if (legacy != null)
                {
                    ThemeCatalog.NormalizeConfig(legacy);
                    try { Save(legacy); } catch { }
                    return legacy;
                }
            }
            catch
            {
                // Eski dosya okunamazsa aşağıdaki varsayılan akışa düşülür.
            }
        }

        if (!System.IO.File.Exists(ConfigPath))
        {
            var defaults = new PopupConfig();
            try { Save(defaults); }
            catch { /* Yazılamayan klasör açılışı engellemesin; varsayılanlarla devam edilir. */ }
            return defaults;
        }

        try
        {
            var json = System.IO.File.ReadAllText(ConfigPath);
            var config = JsonSerializer.Deserialize<PopupConfig>(json, Options);
            if (config == null) return new PopupConfig();
            ThemeCatalog.NormalizeConfig(config);
            return config;
        }
        catch
        {
            TryBackupCorruptFile(ConfigPath);
            return new PopupConfig();
        }
    }

    public static void Save(PopupConfig config)
    {
        WriteAtomic(ConfigPath, JsonSerializer.Serialize(config, Options));
    }

    /// <summary>
    /// Aynı klasörde geçici dosyaya yazıp atomik olarak taşır; yarıda kesilirse mevcut dosya bozulmaz.
    /// </summary>
    internal static void WriteAtomic(string path, string content)
    {
        string? dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            System.IO.Directory.CreateDirectory(dir);

        string temp = path + ".tmp";
        System.IO.File.WriteAllText(temp, content);
        System.IO.File.Move(temp, path, true);
    }

    internal static void TryBackupCorruptFile(string path)
    {
        try
        {
            if (!System.IO.File.Exists(path)) return;
            // Önceki bir yedeği ezmemek için doluysa zaman damgalı ad kullan.
            string backup = path + ".bozuk";
            if (System.IO.File.Exists(backup))
                backup = $"{path}.bozuk-{DateTime.Now:yyyyMMddHHmmss}";
            System.IO.File.Copy(path, backup, true);
        }
        catch
        {
            // Yedekleme başarısız olsa da akış devam etmeli.
        }
    }
}
