using System.Drawing;
using System.Drawing.Drawing2D;
using RetroPopup.Models;

namespace RetroPopup.Rendering;

/// <summary>
/// Veri odaklı ek temalar (<see cref="ExtraThemes"/>) için genel çizim motoru: gradyan zemin,
/// doku katmanı, isteğe bağlı başlık çubuğu, çerçeve ve düğme biçimleri.
/// </summary>
public sealed partial class PopupRenderer
{
    private ExtraStyle? XS => ExtraThemes.Find(_config.Theme);

    private string? ExtraFont() => XS is { Fonts.Length: > 0 } s ? PickFont(s.Fonts) : null;

    private (Color, Color, Color) ExtraEnvelope() =>
        XS == null
            ? (Color.FromArgb(255, 255, 255), Color.FromArgb(198, 226, 252), Color.FromArgb(30, 88, 156))
            : (Lighten(Accent, 70), Accent, Mix(Accent, Color.Black, 0.55f));

    private Color ExtraButtonText(ExtraStyle s)
    {
        if (s.ButtonText != null) return ParseColor(s.ButtonText, Color.White);
        return Luminance(Accent) > 0.45 ? Color.FromArgb(20, 20, 28) : Color.White;
    }

    private TextPalette ExtraPalette(ExtraStyle s)
    {
        Color text = ParseColor(_config.ColorText, Color.White);
        Color msg = ParseColor(_config.ColorMessage, text);
        Color title = text;
        if (s.TitleBar != XTitleBar.None)
            title = Luminance(Primary) > 0.40 ? Color.FromArgb(24, 24, 28) : Color.White;
        return new TextPalette(title, text, msg, ExtraButtonText(s), title, s.Shadow);
    }

    // ===== ARKA PLAN =====

    private void DrawExtraBackground(Graphics g, Rectangle card, GraphicsPath path, ExtraStyle s)
    {
        Color sec = ColSecondary(Color.Gray);
        Color top = s.Lift > 0 ? Lighten(sec, s.Lift) : sec;
        Color end = s.GradEnd != null ? ParseColor(s.GradEnd, Color.Black) : Color.Black;
        Color bottom = Mix(sec, end, s.Shade);
        using (var lg = Grad(card, s.Angle, (0f, top), (1f, bottom))) g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);
        DrawExtraOverlay(g, card, s.Overlay, sec);
        if (s.TitleBar != XTitleBar.None) DrawExtraTitleBar(g, card, s);
        g.Restore(state);
    }

    private void DrawExtraTitleBar(Graphics g, Rectangle card, ExtraStyle s)
    {
        int d = s.Border == XBorder.Bevel ? Scale(3) : 0;
        var header = new Rectangle(card.X + d, card.Y + d, card.Width - d * 2, Scale(48) - d);
        if (s.TitleBar == XTitleBar.Gradient)
        {
            Color end = s.TitleEnd != null ? ParseColor(s.TitleEnd, Lighten(Primary, 70)) : Lighten(Primary, 70);
            using var lg = Grad(header, s.Overlay == XOverlay.Pinstripes ? 90f : 0f, (0f, Primary), (1f, end));
            g.FillRectangle(lg, header);
        }
        else
        {
            using var b = new SolidBrush(Primary);
            g.FillRectangle(b, header);
        }
        using var pen = new Pen(Color.FromArgb(150, Mix(Primary, Color.Black, 0.6f)), 1f);
        g.DrawLine(pen, header.X, header.Bottom, header.Right, header.Bottom);
    }

    private void DrawExtraOverlay(Graphics g, Rectangle card, XOverlay overlay, Color sec)
    {
        switch (overlay)
        {
            case XOverlay.Scanlines:
            {
                using var pen = new Pen(Color.FromArgb(30, 0, 0, 0), 1f);
                for (int y = card.Y; y < card.Bottom; y += Math.Max(2, Scale(3)))
                    g.DrawLine(pen, card.X, y, card.Right, y);
                break;
            }
            case XOverlay.ScanVignette:
                DrawExtraOverlay(g, card, XOverlay.Scanlines, sec);
                DrawExtraOverlay(g, card, XOverlay.Vignette, sec);
                break;
            case XOverlay.Grid:
            {
                int sp = Math.Max(12, Scale(24));
                using var pen = new Pen(Color.FromArgb(38, 255, 255, 255), 1f);
                for (int x = card.X; x < card.Right; x += sp) g.DrawLine(pen, x, card.Y, x, card.Bottom);
                for (int y = card.Y; y < card.Bottom; y += sp) g.DrawLine(pen, card.X, y, card.Right, y);
                break;
            }
            case XOverlay.Dots:
            {
                int sp = Math.Max(3, Scale(4));
                using var b = new SolidBrush(Color.FromArgb(26, 0, 0, 0));
                for (int y = card.Y; y < card.Bottom; y += sp)
                    for (int x = card.X; x < card.Right; x += sp)
                        g.FillRectangle(b, x, y, 1, 1);
                break;
            }
            case XOverlay.Diagonal:
            {
                using var pen = new Pen(Color.FromArgb(16, 255, 255, 255), 1f);
                for (int x = card.X - card.Height; x < card.Right; x += Math.Max(8, Scale(14)))
                    g.DrawLine(pen, x, card.Bottom, x + card.Height, card.Y);
                break;
            }
            case XOverlay.Horizon:
            {
                int hy = card.Y + (int)(card.Height * 0.62);
                int cx = card.X + card.Width / 2;
                int rr = (int)(card.Height * 0.30);
                var sun = new Rectangle(cx - rr, hy - rr, rr * 2, rr * 2);
                using (var sg = Grad(sun, 90f, (0f, Color.FromArgb(70, Accent)), (1f, Color.FromArgb(70, Primary))))
                    g.FillEllipse(sg, sun);
                var floor = new Rectangle(card.X, hy, card.Width, card.Bottom - hy);
                using (var fb = new SolidBrush(Color.FromArgb(235, Mix(sec, Color.Black, 0.5f)))) g.FillRectangle(fb, floor);
                using var pen = new Pen(Color.FromArgb(150, Accent), 1f);
                g.DrawLine(pen, card.X, hy, card.Right, hy);
                for (int i = -8; i <= 8; i++)
                    g.DrawLine(pen, cx + i * card.Width / 6, card.Bottom, cx + i * card.Width / 60, hy);
                for (int k = 1; k <= 6; k++)
                {
                    float t = k / 6f;
                    int y = hy + (int)((card.Bottom - hy) * t * t);
                    g.DrawLine(pen, card.X, y, card.Right, y);
                }
                break;
            }
            case XOverlay.Stars:
            {
                var rnd = new Random(5);
                for (int i = 0; i < 46; i++)
                {
                    int sz = rnd.Next(1, 3);
                    using var b = new SolidBrush(Color.FromArgb(rnd.Next(80, 200), 255, 255, 255));
                    g.FillRectangle(b, card.X + rnd.Next(card.Width), card.Y + rnd.Next(card.Height), sz, sz);
                }
                break;
            }
            case XOverlay.Rain:
            {
                var rnd = new Random(7);
                int cs = Math.Max(6, Scale(9));
                for (int x = card.X; x < card.Right; x += cs)
                {
                    int head = card.Y + rnd.Next(card.Height);
                    int n = rnd.Next(3, 9);
                    for (int j = 0; j < n; j++)
                    {
                        using var b = new SolidBrush(Color.FromArgb(Math.Max(4, 42 - j * 6), Primary));
                        g.FillRectangle(b, x, head - j * cs, cs - 3, cs - 3);
                    }
                }
                break;
            }
            case XOverlay.Checker:
            {
                int cs = Math.Max(8, Scale(14));
                using var b = new SolidBrush(Color.FromArgb(10, 255, 255, 255));
                for (int y = card.Y, r = 0; y < card.Bottom; y += cs, r++)
                    for (int x = card.X + (r % 2) * cs; x < card.Right; x += cs * 2)
                        g.FillRectangle(b, x, y, cs, cs);
                break;
            }
            case XOverlay.Lined:
            {
                using var pen = new Pen(Color.FromArgb(80, Accent), 1f);
                for (int y = card.Y + Scale(60); y < card.Bottom; y += Math.Max(10, Scale(22)))
                    g.DrawLine(pen, card.X, y, card.Right, y);
                using var m = new Pen(Color.FromArgb(150, Primary), 1.2f);
                g.DrawLine(m, card.X + Scale(8), card.Y, card.X + Scale(8), card.Bottom);
                break;
            }
            case XOverlay.Noise:
            {
                var rnd = new Random(11);
                for (int i = 0; i < 700; i++)
                {
                    using var b = new SolidBrush(Color.FromArgb(rnd.Next(8, 22), 60, 40, 10));
                    g.FillRectangle(b, card.X + rnd.Next(card.Width), card.Y + rnd.Next(card.Height), 2, 2);
                }
                DrawExtraOverlay(g, card, XOverlay.Vignette, sec);
                break;
            }
            case XOverlay.Blobs:
            {
                (float x, float y, float w, float h, Color c)[] blobs =
                {
                    (0.05f, 0.15f, 0.55f, 0.95f, Primary),
                    (0.50f, -0.20f, 0.65f, 0.95f, Accent),
                    (0.30f, 0.45f, 0.55f, 0.95f, Mix(Primary, Accent, 0.5f)),
                };
                foreach (var (x, y, w, h, c) in blobs)
                {
                    using var p = new GraphicsPath();
                    p.AddEllipse(card.X + card.Width * x, card.Y + card.Height * y, card.Width * w, card.Height * h);
                    using var pg = new PathGradientBrush(p)
                    {
                        CenterColor = Color.FromArgb(110, c),
                        SurroundColors = new[] { Color.FromArgb(0, c) },
                    };
                    g.FillPath(pg, p);
                }
                break;
            }
            case XOverlay.Pinstripes:
            {
                using var pen = new Pen(Color.FromArgb(22, 140, 140, 150), 1f);
                for (int y = card.Y; y < card.Bottom; y += Math.Max(3, Scale(4)))
                    g.DrawLine(pen, card.X, y, card.Right, y);
                break;
            }
            case XOverlay.TopStripe:
            {
                using var b = new SolidBrush(Primary);
                g.FillRectangle(b, card.X, card.Y, card.Width, Math.Max(3, Scale(5)));
                break;
            }
            case XOverlay.Vignette:
            {
                using var p = new GraphicsPath();
                p.AddRectangle(card);
                using var pg = new PathGradientBrush(p)
                {
                    CenterColor = Color.FromArgb(0, 0, 0, 0),
                    SurroundColors = new[] { Color.FromArgb(150, 0, 0, 0) },
                };
                g.FillRectangle(pg, card);
                break;
            }
        }
    }

    // ===== ÇERÇEVE =====

    private void DrawExtraBorder(Graphics g, Rectangle card, GraphicsPath path, ExtraStyle s)
    {
        Color bc = ParseColor(_config.ColorBorder, Color.Black);
        switch (s.Border)
        {
            case XBorder.Thin:
                using (var pen = new Pen(bc, Math.Max(1f, ScaleF(1.2f)))) g.DrawPath(pen, path);
                break;
            case XBorder.Thick:
                using (var pen = new Pen(bc, Math.Max(2f, ScaleF(3f))))
                using (var ip = RoundedRect(Rectangle.Inflate(card, -1, -1), Math.Max(0, CardRadius - 1)))
                    g.DrawPath(pen, ip);
                break;
            case XBorder.Double:
            {
                using (var pen = new Pen(bc, Math.Max(1.5f, ScaleF(2f)))) g.DrawPath(pen, path);
                var inset = Rectangle.Inflate(card, -Scale(5), -Scale(5));
                using var ip = RoundedRect(inset, Math.Max(0, CardRadius - 4));
                using var p2 = new Pen(Color.FromArgb(120, bc), 1f);
                g.DrawPath(p2, ip);
                break;
            }
            case XBorder.Bevel:
            {
                Color sec = ColSecondary(Color.Gray);
                Color hi = Mix(sec, Color.White, 0.75f), lo = Mix(sec, Color.Black, 0.55f);
                Color dk = Color.FromArgb(255, Mix(sec, Color.Black, 0.8f));
                int x0 = card.X, y0 = card.Y, x1 = card.Right - 1, y1 = card.Bottom - 1;
                using (var p = new Pen(dk)) { g.DrawLine(p, x0, y1, x1, y1); g.DrawLine(p, x1, y0, x1, y1); }
                using (var p = new Pen(hi)) { g.DrawLine(p, x0, y0, x1 - 1, y0); g.DrawLine(p, x0, y0, x0, y1 - 1); }
                using (var p = new Pen(lo)) { g.DrawLine(p, x0 + 1, y1 - 1, x1 - 1, y1 - 1); g.DrawLine(p, x1 - 1, y0 + 1, x1 - 1, y1 - 1); }
                break;
            }
            case XBorder.Corners:
            {
                using (var pen = new Pen(Color.FromArgb(90, bc), 1f))
                    g.DrawRectangle(pen, card.X, card.Y, card.Width - 1, card.Height - 1);
                int len = Math.Max(8, Scale(18));
                using var c = new Pen(bc, Math.Max(2f, ScaleF(2.4f)));
                g.DrawLine(c, card.X, card.Y + len, card.X, card.Y);
                g.DrawLine(c, card.X, card.Y, card.X + len, card.Y);
                g.DrawLine(c, card.Right - 1 - len, card.Bottom - 1, card.Right - 1, card.Bottom - 1);
                g.DrawLine(c, card.Right - 1, card.Bottom - 1, card.Right - 1, card.Bottom - 1 - len);
                break;
            }
            case XBorder.Dialog:
                DrawDialogBorder(g, card, path, bc);
                break;
            case XBorder.Ornate:
                DrawOrnateBorder(g, card, path, bc);
                break;
            case XBorder.Glow:
            {
                using (var wide = new Pen(Color.FromArgb(40, bc), Math.Max(5f, ScaleF(8f)))) g.DrawPath(wide, path);
                using (var mid = new Pen(Color.FromArgb(90, bc), Math.Max(3f, ScaleF(4f)))) g.DrawPath(mid, path);
                using (var core = new Pen(bc, Math.Max(1.2f, ScaleF(1.6f)))) g.DrawPath(core, path);
                break;
            }
            case XBorder.Pixel:
            {
                int px = Math.Max(2, Scale(4));
                using (var b = new SolidBrush(bc))
                {
                    g.FillRectangle(b, card.X, card.Y, card.Width, px);
                    g.FillRectangle(b, card.X, card.Bottom - px, card.Width, px);
                    g.FillRectangle(b, card.X, card.Y, px, card.Height);
                    g.FillRectangle(b, card.Right - px, card.Y, px, card.Height);
                }
                using var line = new Pen(Color.FromArgb(110, 0, 0, 0), 1f);
                g.DrawRectangle(line, card.X + px, card.Y + px, card.Width - px * 2 - 1, card.Height - px * 2 - 1);
                break;
            }
            case XBorder.Hard:
            {
                int t = Math.Max(3, Scale(4));
                using var b = new SolidBrush(bc);
                g.FillRectangle(b, card.X, card.Y, card.Width, t);
                g.FillRectangle(b, card.X, card.Y, t, card.Height);
                g.FillRectangle(b, card.X, card.Bottom - t * 2, card.Width, t * 2);
                g.FillRectangle(b, card.Right - t * 2, card.Y, t * 2, card.Height);
                break;
            }
        }
    }

    // ===== DÜĞMELER =====

    private void DrawExtraButton(Graphics g, Rectangle b, bool hover, Color? accent, ExtraStyle s)
    {
        Color fill = accent ?? Accent;
        if (hover) fill = Lighten(fill, 28);
        Color bc = ParseColor(_config.ColorBorder, Color.Black);
        Color dark = Mix(fill, Color.Black, 0.45f);
        int rad = Math.Max(2, Scale(6));
        switch (s.Button)
        {
            case XButton.Flat:
                using (var br = new SolidBrush(fill)) g.FillRectangle(br, b);
                using (var pen = new Pen(dark, 1f)) g.DrawRectangle(pen, b.X, b.Y, b.Width - 1, b.Height - 1);
                break;
            case XButton.Rounded:
            case XButton.Pill:
            {
                int r = s.Button == XButton.Pill ? b.Height / 2 : rad;
                using (var lg = Grad(b, 90f, (0f, Lighten(fill, 14)), (1f, fill))) FillRoundedBrush(g, lg, b, r);
                using var pen = new Pen(dark, 1f);
                DrawRounded(g, pen, b, r);
                break;
            }
            case XButton.Bevel:
            {
                using (var br = new SolidBrush(fill)) g.FillRectangle(br, b);
                int x1 = b.Right - 1, y1 = b.Bottom - 1;
                using (var p = new Pen(Color.FromArgb(255, 0, 0, 0))) { g.DrawLine(p, b.X, y1, x1, y1); g.DrawLine(p, x1, b.Y, x1, y1); }
                using (var p = new Pen(Lighten(fill, 70))) { g.DrawLine(p, b.X, b.Y, x1 - 1, b.Y); g.DrawLine(p, b.X, b.Y, b.X, y1 - 1); }
                using (var p = new Pen(Mix(fill, Color.Black, 0.45f))) { g.DrawLine(p, b.X + 1, y1 - 1, x1 - 1, y1 - 1); g.DrawLine(p, x1 - 1, b.Y + 1, x1 - 1, y1 - 1); }
                break;
            }
            case XButton.Skew:
                DrawFortniteButton(g, b, false, fill);
                break;
            case XButton.Notched:
            {
                int c = Math.Max(4, Scale(8));
                var pts = new[]
                {
                    new Point(b.X + c, b.Y), new Point(b.Right, b.Y), new Point(b.Right, b.Bottom - c),
                    new Point(b.Right - c, b.Bottom), new Point(b.X, b.Bottom), new Point(b.X, b.Y + c),
                };
                using (var br = new SolidBrush(fill)) g.FillPolygon(br, pts);
                using var pen = new Pen(dark, 1f);
                g.DrawPolygon(pen, pts);
                break;
            }
            case XButton.Framed:
            {
                using (var lg = Grad(b, 90f, (0f, Lighten(fill, 22)), (1f, Mix(fill, Color.Black, 0.35f)))) FillRoundedBrush(g, lg, b, Math.Max(1, rad - 3));
                using (var pen = new Pen(Primary, 1.4f)) DrawRounded(g, pen, b, Math.Max(1, rad - 3));
                using (var pen = new Pen(Color.FromArgb(80, Primary), 1f)) DrawRounded(g, pen, Rectangle.Inflate(b, -3, -3), 1);
                break;
            }
            case XButton.Outline:
            case XButton.Neon:
            {
                Color line = hover ? Lighten(Accent, 40) : Accent;
                if (s.Button == XButton.Neon)
                    using (var glow = new Pen(Color.FromArgb(hover ? 90 : 50, line), Math.Max(4f, ScaleF(6f)))) DrawRounded(g, glow, b, rad);
                using (var br = new SolidBrush(Color.FromArgb(hover ? 70 : 30, line))) FillRoundedBrush(g, br, b, rad);
                using var pen = new Pen(line, Math.Max(1.4f, ScaleF(1.6f)));
                DrawRounded(g, pen, b, rad);
                break;
            }
            case XButton.Glossy:
            {
                int r = b.Height / 2;
                using (var lg = Grad(b, 90f, (0f, Lighten(fill, 40)), (0.5f, fill), (1f, Mix(fill, Color.Black, 0.25f)))) FillRoundedBrush(g, lg, b, r);
                var hl = new Rectangle(b.X + b.Height / 4, b.Y + 2, b.Width - b.Height / 2, b.Height / 2 - 2);
                using (var hb = new SolidBrush(Color.FromArgb(105, 255, 255, 255))) FillRoundedBrush(g, hb, hl, Math.Max(2, hl.Height / 2));
                using var pen = new Pen(dark, 1f);
                DrawRounded(g, pen, b, r);
                break;
            }
            case XButton.Pixel:
            {
                int px = Math.Max(2, Scale(3));
                using (var br = new SolidBrush(Mix(fill, Color.Black, 0.6f))) g.FillRectangle(br, b);
                var inner = Rectangle.Inflate(b, -px, -px);
                using (var br = new SolidBrush(fill)) g.FillRectangle(br, inner);
                using (var hi = new SolidBrush(Lighten(fill, 55)))
                {
                    g.FillRectangle(hi, inner.X, inner.Y, inner.Width, px);
                    g.FillRectangle(hi, inner.X, inner.Y, px, inner.Height);
                }
                using (var lo = new SolidBrush(Mix(fill, Color.Black, 0.35f)))
                {
                    g.FillRectangle(lo, inner.X, inner.Bottom - px, inner.Width, px);
                    g.FillRectangle(lo, inner.Right - px, inner.Y, px, inner.Height);
                }
                break;
            }
            case XButton.Hard:
            {
                int o = Math.Max(2, Scale(3));
                var body = new Rectangle(b.X, b.Y, b.Width - o, b.Height - o);
                using (var sb = new SolidBrush(bc)) g.FillRectangle(sb, b.X + o, b.Y + o, body.Width, body.Height);
                using (var br = new SolidBrush(fill)) g.FillRectangle(br, body);
                using var pen = new Pen(bc, Math.Max(2f, ScaleF(2.4f)));
                g.DrawRectangle(pen, body.X + 1, body.Y + 1, body.Width - 2, body.Height - 2);
                break;
            }
            case XButton.Plain:
            {
                // Siyah çerçeveli beyaz düğme; çerçeve rengi dolgudan bağımsız olduğu için hep görünür.
                using (var br = new SolidBrush(hover ? Mix(fill, bc, 0.14f) : fill)) FillRoundedBrush(g, br, b, Scale(9));
                using var pen = new Pen(bc, Math.Max(1.4f, ScaleF(1.6f)));
                DrawRounded(g, pen, b, Scale(9));
                break;
            }
            case XButton.Chunky:
            {
                int r = Scale(8);
                using (var br = new SolidBrush(fill)) FillRoundedBrush(g, br, b, r);
                using (var black = new Pen(Color.Black, Math.Max(1f, ScaleF(1.2f)))) DrawRounded(g, black, Rectangle.Inflate(b, 1, 1), r + 1);
                using var white = new Pen(Color.White, Math.Max(2.4f, ScaleF(3f)));
                DrawRounded(g, white, Rectangle.Inflate(b, -1, -1), r);
                break;
            }
            case XButton.Glass:
            {
                using (var br = new SolidBrush(Color.FromArgb(hover ? 100 : 56, 255, 255, 255))) FillRoundedBrush(g, br, b, b.Height / 3);
                using var pen = new Pen(Color.FromArgb(160, 255, 255, 255), 1f);
                DrawRounded(g, pen, b, b.Height / 3);
                break;
            }
        }
    }

    private bool DrawExtraClose(Graphics g, Rectangle r, bool hover, TextPalette pal)
    {
        if (XS is not { } s) return false;
        var box = Rectangle.Inflate(r, -Scale(2), -Scale(2));
        DrawExtraButton(g, box, hover, null, s);
        DrawCross(g, box, pal.Button, 1.8f, 0.30f);
        return true;
    }

    private bool DrawExtraAction(Graphics g, Rectangle b, bool hover, TextPalette pal, string text, Color? accent, string? icon)
    {
        if (XS is not { } s) return false;
        DrawExtraButton(g, b, hover, accent, s);
        DrawButtonText(g, b, pal, false, text, icon);
        return true;
    }
}
