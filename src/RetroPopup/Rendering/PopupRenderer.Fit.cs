using System.Drawing;
using System.Drawing.Text;

namespace RetroPopup.Rendering;

public sealed partial class PopupRenderer
{
    // El yazısı fontun ince çizgileri küçük boyutta piksel ızgarasına oturtulunca kopuyor.
    private TextRenderingHint TextHint => ThemeFontFamily() == "Segoe Print"
        ? TextRenderingHint.AntiAlias
        : TextRenderingHint.AntiAliasGridFit;

    /// <summary>Tek satırlık kalın metinlerde (başlık, isim, düğme) inilebilecek en küçük boyut.</summary>
    private float MinFitSize(float size) => Math.Min(size, ScaleFont(9f));

    /// <summary>Metnin çizimde kaplayacağı genişlik; DrawString ile aynı motorla ölçülür.</summary>
    private static int MeasureLine(Graphics g, string text, string family, float size)
    {
        using var font = new Font(family, size, FontStyle.Bold);
        using var format = SingleLine();
        return (int)Math.Ceiling(g.MeasureString(text, font, int.MaxValue, format).Width);
    }

    /// <summary>Metin genişliğe sığana kadar boyutu küçültür; alt sınırda hâlâ sığmıyorsa çizim "…" ile keser.</summary>
    internal float FitLineSize(Graphics g, string? text, string family, float size, float width)
    {
        float min = MinFitSize(size);
        while (size > min && !string.IsNullOrEmpty(text) && MeasureLine(g, text, family, size) > width)
            size = Math.Max(min, size - 0.5f);
        return size;
    }
}
