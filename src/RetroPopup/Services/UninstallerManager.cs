using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace RetroPopup.Services;

/// <summary>
/// Bağımsız kaldırma betiği (uninstall.bat) ile ilgili işlemler: exe'nin yanına
/// kopyalama ve çalıştırma. Bat dosyası exe'ye gömülü kaynaktan birebir yazılır;
/// mevcut dosyanın üzerine asla yazılmaz.
/// </summary>
public static class UninstallerManager
{
    public const string BatFileName = "uninstall.bat";
    private const string ResourceName = "RetroPopup.uninstall.bat";

    /// <summary>
    /// Exe'nin yanında uninstall.bat yoksa oluşturur ve yolunu döndürür.
    /// Yazma başarısız olursa (ör. Program Files altında) sessizce null döner.
    /// </summary>
    public static string? EnsureUninstallBat()
    {
        try
        {
            string? exePath = Environment.ProcessPath ?? Application.ExecutablePath;
            if (string.IsNullOrWhiteSpace(exePath)) return null;

            string? directory = Path.GetDirectoryName(exePath);
            if (string.IsNullOrWhiteSpace(directory)) return null;

            string target = Path.Combine(directory, BatFileName);
            if (File.Exists(target)) return target;

            Assembly assembly = typeof(UninstallerManager).Assembly;
            using Stream? resource = assembly.GetManifestResourceStream(ResourceName);
            if (resource == null) return null;

            try
            {
                using var file = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                resource.CopyTo(file);
                return target;
            }
            catch (IOException) when (File.Exists(target))
            {
                // Başka bir örnek aynı anda oluşturmuş olabilir.
                return target;
            }
        }
        catch
        {
            // Yazma izni yoksa uygulama çökmemeli.
            return null;
        }
    }

    /// <summary>
    /// Bat dosyasını oluşturup bağımsız bir konsol penceresinde başlatır.
    /// </summary>
    public static bool TryLaunchUninstall()
    {
        string? batPath = EnsureUninstallBat();
        if (batPath == null || !File.Exists(batPath)) return false;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = batPath,
                WorkingDirectory = Path.GetDirectoryName(batPath) ?? string.Empty,
                UseShellExecute = true,
            });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
