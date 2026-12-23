using System.Drawing;
using System.Reflection;

namespace RetroPopup.UI;

/// <summary>
/// Uygulama ikonu (RetroPopup.ico). Exe ikonuyla aynı kaynaktan yüklenir ve
/// pencerelere bağımsız bir kopya olarak atanır.
/// </summary>
internal static class AppIcon
{
    private const string ResourceName = "RetroPopup.app.ico";
    private static readonly Icon? Source = Load();

    private static Icon? Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
        return stream == null ? null : new Icon(stream);
    }

    public static Icon? Create() => Source == null ? null : (Icon)Source.Clone();
}
