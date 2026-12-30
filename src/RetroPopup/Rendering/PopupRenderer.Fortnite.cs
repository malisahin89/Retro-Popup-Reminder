using System.Drawing;
using System.Drawing.Drawing2D;
using RetroPopup.Models;

namespace RetroPopup.Rendering;

/// <summary>
/// Fortnite'tan esinlenen tema: canlı mor-mavi gradyan, eğik ışık huzmeleri, sarı vurgu ve
/// paralelkenar düğmeler. Logo veya telifli yazı tipi kullanılmaz; her şey kodla çizilir.
/// </summary>
public sealed partial class PopupRenderer
{
    private void DrawFortniteBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color baseColor = ColSecondary(Color.FromArgb(42, 27, 110));
        using (var lg = Grad(card, 60f, (0f, Lighten(baseColor, 22)), (1f, Mix(baseColor, Color.Black, 0.55f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Eğik ışık huzmeleri
        int step = Math.Max(24, Scale(46));
        int skew = card.Height / 2;
        for (int x = card.X - skew, i = 0; x < card.Right; x += step, i++)
        {
            int w = (i % 3 == 0) ? step / 2 : step / 4;
            var pts = new[]
            {
                new Point(x, card.Bottom), new Point(x + w, card.Bottom),
                new Point(x + w + skew, card.Y), new Point(x + skew, card.Y),
            };
            using var b = new SolidBrush(Color.FromArgb(i % 3 == 0 ? 20 : 10, 255, 255, 255));
            g.FillPolygon(b, pts);
        }

        // Sol alttan camgöbeği parıltı
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(card.X - card.Width * 0.25f, card.Bottom - card.Height * 0.6f, card.Width * 0.9f, card.Height * 1.2f);
            using var pg = new PathGradientBrush(p)
            {
                CenterColor = Color.FromArgb(90, Accent),
                SurroundColors = new[] { Color.FromArgb(0, Accent) },
            };
            g.FillPath(pg, p);
        }

        // Üstte sarı şerit ve başlık altı eğik ayırıcı
        int bar = Math.Max(3, Scale(5));
        using (var yb = new SolidBrush(Primary)) g.FillRectangle(yb, card.X, card.Y, card.Width, bar);
        int sepY = card.Y + Scale(52);
        using (var pen = new Pen(Color.FromArgb(80, 255, 255, 255), 1f))
            g.DrawLine(pen, card.X + Scale(16), sepY, card.Right - Scale(16), sepY);
        var tick = new[]
        {
            new Point(card.X + Scale(16), sepY - Scale(2)), new Point(card.X + Scale(70), sepY - Scale(2)),
            new Point(card.X + Scale(64), sepY + Scale(2)), new Point(card.X + Scale(16), sepY + Scale(2)),
        };
        using (var yb = new SolidBrush(Primary)) g.FillPolygon(yb, tick);
        g.Restore(state);
    }

    private void DrawFortniteBorder(Graphics g, Rectangle card)
    {
        Color dark = ParseColor(_config.ColorBorder, Color.FromArgb(11, 10, 42));
        using (var pen = new Pen(dark, Math.Max(2f, ScaleF(2.4f))))
            g.DrawRectangle(pen, card.X + 1, card.Y + 1, card.Width - 3, card.Height - 3);
        using (var pen = new Pen(Color.FromArgb(170, Accent), 1f))
            g.DrawRectangle(pen, card.X + Scale(4), card.Y + Scale(4), card.Width - Scale(8) - 1, card.Height - Scale(8) - 1);

        // Sağ alt köşede sarı eğik işaret
        int n = Math.Max(10, Scale(22));
        var pts = new[]
        {
            new Point(card.Right - 1, card.Bottom - 1 - n), new Point(card.Right - 1, card.Bottom - 1),
            new Point(card.Right - 1 - n, card.Bottom - 1),
        };
        using var yb = new SolidBrush(Primary);
        g.FillPolygon(yb, pts);
    }

    /// <summary>Eğik (paralelkenar) düğme gövdesi.</summary>
    private static Point[] Parallelogram(Rectangle b, int slant) => new[]
    {
        new Point(b.X + slant, b.Y), new Point(b.Right, b.Y),
        new Point(b.Right - slant, b.Bottom), new Point(b.X, b.Bottom),
    };

    private void DrawFortniteButton(Graphics g, Rectangle b, bool hover, Color? accent)
    {
        Color yellow = accent ?? Primary;
        Color fill = hover ? Lighten(yellow, 34) : yellow;
        int slant = Math.Max(4, b.Height / 5);
        var pts = Parallelogram(b, slant);
        var shadow = Parallelogram(new Rectangle(b.X + 1, b.Y + Math.Max(2, Scale(3)), b.Width, b.Height), slant);
        using (var sb = new SolidBrush(Color.FromArgb(150, 8, 6, 36))) g.FillPolygon(sb, shadow);
        using (var lg = Grad(b, 90f, (0f, Lighten(fill, 18)), (1f, Mix(fill, Color.Black, 0.12f))))
            g.FillPolygon(lg, pts);
        using (var pen = new Pen(Color.FromArgb(220, 11, 10, 42), 1.4f)) g.DrawPolygon(pen, pts);
    }
}
