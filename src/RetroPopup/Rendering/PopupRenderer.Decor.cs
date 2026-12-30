using System.Drawing;
using System.Drawing.Drawing2D;
using RetroPopup.Models;

namespace RetroPopup.Rendering;

/// <summary>Tek temaya özgü süsler: Winamp ekranı, vizör ikonu ve oyun diyalog çerçeveleri.</summary>
public sealed partial class PopupRenderer
{
    private XDecor Decor => XS?.Decor ?? XDecor.None;

    /// <summary>Winamp başlığında yazının sağında kalan altın çizgiler.</summary>
    private void DrawWinampTitleLines(Graphics g, RectangleF titleRect, int titleWidth)
    {
        float left = titleRect.X + Math.Min(titleRect.Width, titleWidth) + Scale(8);
        float width = titleRect.Right - left;
        if (width < Scale(12)) return;

        using var gold = new SolidBrush(Color.FromArgb(214, 184, 106));
        float middle = titleRect.Y + titleRect.Height / 2f;
        for (int i = -1; i <= 1; i += 2)
            g.FillRectangle(gold, left, middle + i * Scale(4), width, Math.Max(1, Scale(2)));
    }

    /// <summary>İsim ve mesajın arkasındaki siyah LCD paneli ve köşesindeki ekolayzır.</summary>
    private void DrawLcdPanel(Graphics g, RectangleF nameRect, RectangleF msgRect)
    {
        var panel = Rectangle.Round(RectangleF.Union(nameRect, msgRect));
        panel.Inflate(Scale(8), Scale(3));
        using (var black = new SolidBrush(Color.FromArgb(255, 4, 8, 4))) g.FillRectangle(black, panel);
        using (var edge = new Pen(Color.FromArgb(110, 255, 255, 255), 1f))
        {
            g.DrawLine(edge, panel.X, panel.Bottom, panel.Right, panel.Bottom);
            g.DrawLine(edge, panel.Right, panel.Y, panel.Right, panel.Bottom);
        }

        int[] levels = { 3, 6, 9, 7, 10, 5, 8, 4, 6, 2 };
        int bar = Math.Max(2, Scale(4)), unit = Math.Max(1, Scale(3));
        int x = panel.Right - levels.Length * (bar + 1) - Scale(6);
        foreach (int level in levels)
        {
            for (int i = 0; i < level; i++)
            {
                using var b = new SolidBrush(i >= 7 ? Color.FromArgb(150, 230, 190, 40) : Color.FromArgb(110, 0, 224, 0));
                g.FillRectangle(b, x, panel.Bottom - Scale(3) - (i + 1) * unit, bar, Math.Max(1, unit - 1));
            }
            x += bar + 1;
        }
    }

    /// <summary>Zarf yerine uzay kaskı vizörü (özgün, sade bir şekil).</summary>
    private void DrawVisor(Graphics g, Rectangle r)
    {
        using GraphicsPath shell = RoundedRect(r, r.Height / 2);
        using (var lg = Grad(r, 90f, (0f, Color.FromArgb(178, 224, 236)), (1f, Color.FromArgb(84, 140, 164))))
            g.FillPath(lg, shell);
        using (var outline = new Pen(Color.Black, Math.Max(2f, ScaleF(2.6f)))) g.DrawPath(outline, shell);
        using var shine = new SolidBrush(Color.FromArgb(235, 255, 255, 255));
        g.FillEllipse(shine, r.X + r.Width * 0.42f, r.Y + r.Height * 0.16f, r.Width * 0.38f, r.Height * 0.24f);
    }

    /// <summary>Oyun konuşma kutusu: kalın koyu dış çizgi ve içte renkli ikinci çerçeve.</summary>
    private void DrawDialogBorder(Graphics g, Rectangle card, GraphicsPath path, Color outer)
    {
        using (var pen = new Pen(outer, Math.Max(3f, ScaleF(4f)))) g.DrawPath(pen, path);
        var inset = Rectangle.Inflate(card, -Scale(6), -Scale(6));
        using var ip = RoundedRect(inset, Math.Max(1, CardRadius - Scale(5)));
        using var line = new Pen(Primary, Math.Max(1.5f, ScaleF(2f)));
        g.DrawPath(line, ip);
    }

    /// <summary>Çift altın çizgi ve köşelerde kıvrımlı süsler.</summary>
    private void DrawOrnateBorder(Graphics g, Rectangle card, GraphicsPath path, Color gold)
    {
        using (var outer = new Pen(gold, Math.Max(1.5f, ScaleF(2f)))) g.DrawPath(outer, path);
        var inset = Rectangle.Inflate(card, -Scale(5), -Scale(5));
        using (var thin = new Pen(Color.FromArgb(130, gold), 1f))
            g.DrawRectangle(thin, inset.X, inset.Y, inset.Width - 1, inset.Height - 1);

        int r = Scale(9);
        using var curl = new Pen(gold, Math.Max(1.5f, ScaleF(1.8f)));
        g.DrawArc(curl, inset.X - r, inset.Y - r, r * 2, r * 2, 0, 90);
        g.DrawArc(curl, inset.Right - r, inset.Y - r, r * 2, r * 2, 90, 90);
        g.DrawArc(curl, inset.Right - r, inset.Bottom - r, r * 2, r * 2, 180, 90);
        g.DrawArc(curl, inset.X - r, inset.Bottom - r, r * 2, r * 2, 270, 90);
    }
}
