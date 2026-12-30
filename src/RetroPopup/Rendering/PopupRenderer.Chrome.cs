using System.Drawing;
using System.Drawing.Drawing2D;
using RetroPopup.Models;

namespace RetroPopup.Rendering;

/// <summary>
/// İşletim sistemine özgü pencere başlıkları: kapatma düğmesi solda, başlık ortada ve zarf ikonu yok.
/// </summary>
public sealed partial class PopupRenderer
{
    private XChrome Chrome => XS?.Chrome ?? XChrome.Default;

    private Rectangle ChromeCloseRect(Rectangle card) => Chrome switch
    {
        XChrome.Amiga => new Rectangle(card.X + Scale(9), card.Y + Scale(10), Scale(28), Scale(28)),
        _ => new Rectangle(card.X + Scale(11), card.Y + Scale(14), Scale(20), Scale(20)),
    };

    internal RectangleF TitleRect(Rectangle card)
    {
        float y = card.Y + Scale(12);
        if (Chrome == XChrome.Default)
        {
            int x = card.X + Scale(66);
            return new RectangleF(x, y, Math.Max(Scale(40), CloseRect.X - x - Scale(6)), Scale(30));
        }

        // İki yanda eşit pay: başlık pencerenin tam ortasında durur.
        int side = Chrome switch { XChrome.Aqua => Scale(80), XChrome.Amiga => Scale(48), _ => Scale(42) };
        return new RectangleF(card.X + side, y, Math.Max(Scale(40), card.Width - side * 2), Scale(30));
    }

    /// <summary>Başlık çubuğundaki sürükleme çizgileri ve başlığın arkasındaki boşluk.</summary>
    private void DrawTitleStripes(Graphics g, Rectangle card, RectangleF titleRect, int titleWidth, TextPalette pal)
    {
        if (Decor == XDecor.Winamp) { DrawWinampTitleLines(g, titleRect, titleWidth); return; }
        if (Chrome is not (XChrome.ClassicMac or XChrome.Amiga)) return;

        bool amiga = Chrome == XChrome.Amiga;
        Color line = amiga ? ColSecondary(Color.FromArgb(0, 85, 170)) : pal.Title;
        int left = card.X + Scale(6), width = card.Width - Scale(12);
        using (var brush = new SolidBrush(line))
        {
            int count = amiga ? 2 : 6;
            int step = Scale(amiga ? 12 : 4);
            int thickness = Math.Max(1, Scale(amiga ? 5 : 1));
            int top = card.Y + Scale(amiga ? 15 : 14);
            for (int i = 0; i < count; i++)
                g.FillRectangle(brush, left, top + i * step, width, thickness);
        }

        float gap = Math.Min(titleRect.Width, titleWidth) + Scale(16);
        using var back = new SolidBrush(Primary);
        g.FillRectangle(back, titleRect.X + (titleRect.Width - gap) / 2f, titleRect.Y, gap, titleRect.Height);
    }

    private bool DrawChromeClose(Graphics g, Rectangle r, bool hover)
    {
        switch (Chrome)
        {
            case XChrome.Aqua:
                DrawTrafficLights(g, r, hover);
                return true;
            case XChrome.ClassicMac:
                DrawMacCloseBox(g, r, hover);
                return true;
            case XChrome.Amiga:
                DrawAmigaGadgets(g, r, hover);
                return true;
            default:
                return false;
        }
    }

    // Yalnızca kırmızı düğme çalışır; sarı ve yeşil pencerenin görünümü için çizilir.
    private void DrawTrafficLights(Graphics g, Rectangle close, bool hover)
    {
        Color[] colors = { Color.FromArgb(255, 95, 87), Color.FromArgb(254, 188, 46), Color.FromArgb(40, 200, 64) };
        int d = Scale(14);
        int x = close.X + (close.Width - d) / 2;
        int y = close.Y + (close.Height - d) / 2;

        for (int i = 0; i < colors.Length; i++)
        {
            var dot = new Rectangle(x + i * Scale(22), y, d, d);
            using (var lg = Grad(dot, 90f, (0f, Lighten(colors[i], 45)), (1f, colors[i])))
                g.FillEllipse(lg, dot);
            using var pen = new Pen(Mix(colors[i], Color.Black, 0.35f), 1f);
            g.DrawEllipse(pen, dot);
        }

        if (hover) DrawCross(g, new Rectangle(x, y, d, d), Color.FromArgb(110, 0, 0), 1.4f, 0.28f);
    }

    private void DrawMacCloseBox(Graphics g, Rectangle close, bool hover)
    {
        // Kutunun çevresindeki boşluk onu çizgilerden ayırır.
        using (var back = new SolidBrush(Primary)) g.FillRectangle(back, close);
        var box = Rectangle.Inflate(close, -Scale(3), -Scale(3));
        Color ink = ParseColor(_config.ColorBorder, Color.Black);
        using (var pen = new Pen(ink, Math.Max(1f, ScaleF(1.4f)))) g.DrawRectangle(pen, box);
        if (hover) DrawCross(g, box, ink, 1.4f, 0.18f);
    }

    private void DrawAmigaGadgets(Graphics g, Rectangle close, bool hover)
    {
        Color blue = ColSecondary(Color.FromArgb(0, 85, 170));
        using var ink = new SolidBrush(blue);
        using var paper = new SolidBrush(hover ? Accent : Primary);
        using var pen = new Pen(blue, Math.Max(2f, ScaleF(2.4f)));

        g.FillRectangle(paper, close);
        g.DrawRectangle(pen, Rectangle.Inflate(close, -Scale(3), -Scale(3)));
        g.FillRectangle(ink, Rectangle.Inflate(close, -Scale(11), -Scale(11)));

        // Sağdaki derinlik düğmesi (üst üste iki pencere); yalnızca görünüm.
        var depth = close with { X = Card.Right - (close.X - Card.X) - close.Width };
        using var back = new SolidBrush(Primary);
        g.FillRectangle(back, depth);
        var rear = new Rectangle(depth.X + Scale(3), depth.Y + Scale(3), Scale(15), Scale(15));
        var front = new Rectangle(depth.X + Scale(10), depth.Y + Scale(10), Scale(15), Scale(15));
        g.DrawRectangle(pen, rear);
        g.FillRectangle(ink, front);
    }
}
