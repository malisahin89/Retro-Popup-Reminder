using System.Drawing;
using RetroPopup.Models;
using System.Drawing.Drawing2D;

namespace RetroPopup.Rendering;

public sealed partial class PopupRenderer
{
    private static void DrawRounded(Graphics g, Pen pen, Rectangle r, int radius)
    {
        using GraphicsPath p = RoundedRect(r, radius);
        g.DrawPath(pen, p);
    }

    private static void FillRounded(Graphics g, Brush brush, Rectangle r, int radius)
    {
        using GraphicsPath p = RoundedRect(r, radius);
        g.FillPath(brush, p);
    }

    // ===== KAPATMA DÜĞMESİ =====

    private void DrawCloseButton(Graphics g, Rectangle r, bool hover, TextPalette pal)
    {
        if (DrawExtraCloseButton(g, r, hover, pal)) return;
        switch (_config.Theme)
        {
            case ThemeCatalog.WindowsXp:
            {
                // XP'nin kırmızı kapatma düğmesi her zaman görünür.
                int rad = Math.Max(1, Scale(3));
                Rectangle box = Rectangle.Inflate(r, -Scale(1), -Scale(1));
                using GraphicsPath p = RoundedRect(box, rad);
                using (var lg = Grad(box, 90f,
                    (0f, hover ? Color.FromArgb(255, 246, 168, 156) : Color.FromArgb(255, 240, 138, 122)),
                    (0.5f, hover ? Color.FromArgb(255, 226, 78, 58) : Color.FromArgb(255, 210, 64, 46)),
                    (1f, hover ? Color.FromArgb(255, 186, 38, 22) : Color.FromArgb(255, 166, 34, 20))))
                    g.FillPath(lg, p);
                using (var pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1f))
                    g.DrawPath(pen, p);
                using (var pen = new Pen(Color.FromArgb(180, 110, 10, 0), 1f))
                    DrawRounded(g, pen, Rectangle.Inflate(box, 1, 1), rad + 1);
                DrawCross(g, box, Color.White, 2.1f, 0.30f);
                break;
            }
            case ThemeCatalog.Windows8:
            {
                if (hover)
                {
                    using GraphicsPath p = RoundedRect(r, Scale(2));
                    using var b = new SolidBrush(Color.FromArgb(255, 196, 43, 28));
                    g.FillPath(b, p);
                }
                DrawCross(g, r, hover ? Color.White : Color.FromArgb(235, 235, 235), 1.9f, 0.30f);
                break;
            }
            case ThemeCatalog.Windows10:
            {
                if (hover)
                {
                    using GraphicsPath p = RoundedRect(r, Scale(4));
                    using var b = new SolidBrush(Color.FromArgb(255, 232, 17, 35));
                    g.FillPath(b, p);
                }
                DrawCross(g, r, hover ? Color.White : Color.FromArgb(70, 74, 84), 1.8f, 0.32f);
                break;
            }
            case ThemeCatalog.WindowsVista:
            case ThemeCatalog.Windows7:
            case ThemeCatalog.GlassAero:
            case ThemeCatalog.ClassicMsn:
            default:
            {
                if (hover)
                {
                    // Aero tarzı kırmızı cam düğme
                    Rectangle box = r;
                    using GraphicsPath p = RoundedRect(box, Scale(5));
                    using (var lg = Grad(box, 90f,
                        (0f, Color.FromArgb(240, 246, 96, 74)),
                        (0.5f, Color.FromArgb(240, 214, 44, 26)),
                        (1f, Color.FromArgb(240, 156, 24, 12))))
                        g.FillPath(lg, p);
                    var gloss = new Rectangle(box.X + 2, box.Y + 2, box.Width - 4, Math.Max(4, box.Height / 2 - 1));
                    using GraphicsPath gp = RoundedRect(gloss, Math.Max(1, Scale(4)));
                    using (var lg = Grad(gloss, 90f,
                        (0f, Color.FromArgb(150, 255, 255, 255)),
                        (1f, Color.FromArgb(0, 255, 255, 255))))
                        g.FillPath(lg, gp);
                    using (var pen = new Pen(Color.FromArgb(190, 255, 220, 210), 1f))
                        g.DrawPath(pen, p);
                    DrawCross(g, box, Color.White, 1.9f, 0.30f);
                }
                else
                {
                    DrawCross(g, r, Color.FromArgb(210, pal.CloseGlyph), 1.8f, 0.32f);
                }
                break;
            }
        }
    }

    private void DrawCross(Graphics g, Rectangle r, Color color, float width, float insetRatio)
    {
        using var pen = new Pen(color, ScaleF(width)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        int padX = (int)(r.Width * insetRatio);
        int padY = (int)(r.Height * insetRatio);
        g.DrawLine(pen, r.Left + padX, r.Top + padY, r.Right - padX, r.Bottom - padY);
        g.DrawLine(pen, r.Right - padX, r.Top + padY, r.Left + padX, r.Bottom - padY);
    }

    // ===== EYLEM DÜĞMESİ =====

    private void DrawActionButton(Graphics g, Rectangle b, bool hover, TextPalette pal, string text, Color? accent = null, string? icon = null)
    {
        Color? effectiveAccent = accent is { A: > 0 } ? accent : null;
        Color primary = effectiveAccent ?? Primary;
        Color secondary = effectiveAccent is Color ac ? Mix(ac, Color.Black, 0.35f) : Secondary;

        if (DrawExtraActionButton(g, b, hover, pal, text, effectiveAccent, icon)) return;

        switch (_config.Theme)
        {
            case ThemeCatalog.WindowsXp:
            {
                int rad = Math.Max(2, Scale(5));
                using GraphicsPath p = RoundedRect(b, rad);
                using (var sh = new SolidBrush(Color.FromArgb(60, 0, 20, 60)))
                    FillRounded(g, sh, new Rectangle(b.X, b.Y + Scale(1), b.Width, b.Height), rad);
                Color c1 = effectiveAccent is Color xa ? Mix(Color.FromArgb(110, 178, 248), xa, 0.62f) : Color.FromArgb(110, 178, 248);
                Color c2 = effectiveAccent is Color xb ? Mix(Color.FromArgb(46, 122, 224), xb, 0.62f) : Color.FromArgb(46, 122, 224);
                Color c3 = effectiveAccent is Color xc ? Mix(Color.FromArgb(26, 98, 198), xc, 0.62f) : Color.FromArgb(26, 98, 198);
                Color c4 = effectiveAccent is Color xd ? Mix(Color.FromArgb(16, 72, 166), xd, 0.62f) : Color.FromArgb(16, 72, 166);
                using (var lg = Grad(b, 90f,
                    (0f, hover ? Lighten(c1, 20) : c1),
                    (0.48f, hover ? Lighten(c2, 16) : c2),
                    (0.52f, hover ? Lighten(c3, 14) : c3),
                    (1f, hover ? Lighten(c4, 12) : c4)))
                    g.FillPath(lg, p);
                var gloss = new Rectangle(b.X + Scale(1), b.Y + Scale(1), b.Width - Scale(2), Math.Max(4, (int)(b.Height * 0.50f)));
                using (GraphicsPath gp = RoundedRect(gloss, Math.Max(1, rad - 1)))
                using (var lg = Grad(gloss, 90f,
                    (0f, Color.FromArgb(150, 255, 255, 255)),
                    (1f, Color.FromArgb(0, 255, 255, 255))))
                    g.FillPath(lg, gp);
                using (var pen = new Pen(Color.FromArgb(255, 0, 52, 112), ScaleF(1.3f)))
                    g.DrawPath(pen, p);
                using (var pen = new Pen(Color.FromArgb(100, 255, 255, 255), 1f))
                    DrawRounded(g, pen, Rectangle.Inflate(b, -1, -1), Math.Max(1, rad - 1));
                DrawButtonText(g, b, pal, true, text, icon);
                break;
            }
            case ThemeCatalog.Windows8:
            {
                Color fill = hover ? Lighten(primary, 18) : primary;
                using GraphicsPath p = RoundedRect(b, Scale(2));
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, p);
                using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                    g.DrawLine(pen, b.X + 2, b.Y + 1, b.Right - 2, b.Y + 1);
                DrawButtonText(g, b, pal, false, text, icon);
                break;
            }
            case ThemeCatalog.Windows10:
            {
                Color fill = hover ? Lighten(primary, 14) : primary;
                int rad = Math.Max(2, Scale(4));
                using GraphicsPath p = RoundedRect(b, rad);
                using (var sh = new SolidBrush(Color.FromArgb(34, 0, 20, 50)))
                    FillRounded(g, sh, new Rectangle(b.X, b.Y + Scale(1), b.Width, b.Height), rad);
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, p);
                using (var pen = new Pen(Color.FromArgb(255, Lighten(fill, 28)), 1f))
                    g.DrawPath(pen, p);
                DrawButtonText(g, b, pal, false, text, icon);
                break;
            }
            case ThemeCatalog.WindowsVista:
            case ThemeCatalog.Windows7:
            case ThemeCatalog.GlassAero:
            {
                int rad = Math.Max(2, Scale(5));
                using GraphicsPath p = RoundedRect(b, rad);
                using (var sh = new SolidBrush(Color.FromArgb(45, 0, 8, 22)))
                    FillRounded(g, sh, new Rectangle(b.X, b.Y + Scale(1), b.Width, b.Height), rad);
                Color top = effectiveAccent is Color aa ? Mix(Color.FromArgb(240, 250, 255), aa, 0.45f) : Color.FromArgb(240, 250, 255);
                Color mid = effectiveAccent is Color ab ? Mix(Color.FromArgb(156, 208, 246), ab, 0.55f) : Color.FromArgb(156, 208, 246);
                Color low = effectiveAccent is Color acs ? Mix(Color.FromArgb(92, 160, 224), acs, 0.60f) : Color.FromArgb(92, 160, 224);
                Color bot = effectiveAccent is Color ad ? Mix(Color.FromArgb(52, 118, 186), ad, 0.60f) : Color.FromArgb(52, 118, 186);
                using (var lg = Grad(b, 90f,
                    (0f, Color.FromArgb(hover ? 225 : 190, top)),
                    (0.48f, Color.FromArgb(hover ? 195 : 160, mid)),
                    (0.52f, Color.FromArgb(hover ? 175 : 140, low)),
                    (1f, Color.FromArgb(hover ? 200 : 165, bot))))
                    g.FillPath(lg, p);
                var gloss = new Rectangle(b.X + Scale(1), b.Y + Scale(1), b.Width - Scale(2), Math.Max(4, (int)(b.Height * 0.50f)));
                using (GraphicsPath gp = RoundedRect(gloss, Math.Max(1, rad - 1)))
                using (var lg = Grad(gloss, 90f,
                    (0f, Color.FromArgb(hover ? 160 : 125, 255, 255, 255)),
                    (1f, Color.FromArgb(0, 255, 255, 255))))
                    g.FillPath(lg, gp);
                using (var pen = new Pen(Color.FromArgb(220, 235, 247, 255), ScaleF(1.2f)))
                    g.DrawPath(pen, p);
                using (var pen = new Pen(Color.FromArgb(90, 20, 50, 100), 1f))
                    DrawRounded(g, pen, Rectangle.Inflate(b, 1, 1), rad + 1);
                DrawButtonText(g, b, pal, true, text, icon);
                break;
            }
            default: // Classic MSN
            {
                int rad = Math.Max(2, Scale(7));
                using GraphicsPath p = RoundedRect(b, rad);
                using (var sh = new SolidBrush(Color.FromArgb(70, 0, 8, 28)))
                    FillRounded(g, sh, new Rectangle(b.X, b.Y + Scale(1), b.Width, b.Height), rad);

                Color top = hover ? Lighten(primary, 18) : primary;
                Color bottom = hover ? Lighten(secondary, 12) : secondary;
                using (var lg = Grad(b, 90f,
                    (0f, Mix(top, Color.White, 0.35f)),
                    (0.48f, top),
                    (1f, bottom)))
                    g.FillPath(lg, p);

                var gloss = new Rectangle(b.X + Scale(1), b.Y + Scale(1), b.Width - Scale(2), Math.Max(4, (int)(b.Height * 0.50f)));
                using (GraphicsPath gp = RoundedRect(gloss, Math.Max(1, rad - 1)))
                using (var lg = Grad(gloss, 90f,
                    (0f, Color.FromArgb(130, 255, 255, 255)),
                    (1f, Color.FromArgb(0, 255, 255, 255))))
                    g.FillPath(lg, gp);

                using (var pen = new Pen(Color.FromArgb(220, 2, 28, 68), ScaleF(1.2f)))
                    g.DrawPath(pen, p);
                using (var pen = new Pen(Color.FromArgb(90, 190, 228, 255), 1f))
                    DrawRounded(g, pen, Rectangle.Inflate(b, -1, -1), Math.Max(1, rad - 1));

                DrawButtonText(g, b, pal, true, text, icon);
                break;
            }
        }
    }

    private void DrawButtonText(Graphics g, Rectangle b, TextPalette pal, bool shadow, string text, string? icon = null)
    {
        string family = ThemeFontFamily() ?? (_config.Theme is ThemeCatalog.WindowsXp or ThemeCatalog.ClassicMsn
            ? PickFont("Tahoma", "Segoe UI")
            : PickFont("Segoe UI Semibold", "Segoe UI"));
        using Font font = new(family, ScaleFont(_config.FontSizeButton), FontStyle.Bold);
        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        var textRect = new RectangleF(b.X + Scale(8), b.Y, b.Width - Scale(16), b.Height);
        if (!string.IsNullOrWhiteSpace(icon) && b.Width > Scale(42))
        {
            DrawActionIcon(g, new Rectangle(b.X + Scale(10), b.Y, Scale(14), b.Height), icon!, pal.Button);
            textRect = new RectangleF(b.X + Scale(26), b.Y, Math.Max(Scale(8), b.Width - Scale(32)), b.Height);
        }
        DrawText(g, text ?? string.Empty, font, pal.Button, textRect, sf, shadow);
    }

    private void DrawActionIcon(Graphics g, Rectangle r, string icon, Color color)
    {
        string key = icon.Trim().ToLowerInvariant();
        int cx = r.X + r.Width / 2;
        int cy = r.Y + r.Height / 2;
        int s = Math.Max(4, Math.Min(r.Width, r.Height) / 2 - Scale(1));
        using var pen = new Pen(color, ScaleF(1.5f)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var brush = new SolidBrush(color);
        switch (key)
        {
            case "close":
            case "x":
                g.DrawLine(pen, cx - s, cy - s, cx + s, cy + s);
                g.DrawLine(pen, cx + s, cy - s, cx - s, cy + s);
                break;
            case "closeall":
            case "all":
                g.DrawLine(pen, cx - s, cy - s, cx, cy);
                g.DrawLine(pen, cx + s, cy - s, cx, cy);
                g.DrawLine(pen, cx, cy, cx - s, cy + s);
                g.DrawLine(pen, cx, cy, cx + s, cy + s);
                break;
            case "play":
            case "program":
            case "run":
            {
                PointF[] tri = { new(cx - s / 2f, cy - s), new(cx + s, cy), new(cx - s / 2f, cy + s) };
                g.FillPolygon(brush, tri);
                break;
            }
            case "folder":
                g.DrawRectangle(pen, cx - s, cy - s / 2, s * 2, (int)(s * 1.4f));
                g.DrawLine(pen, cx - s, cy - s, cx - s / 3, cy - s);
                g.DrawLine(pen, cx - s / 3, cy - s, cx, cy - s / 2);
                break;
            case "file":
            case "doc":
                g.DrawRectangle(pen, cx - (int)(s * 0.8f), cy - s, (int)(s * 1.6f), s * 2);
                g.DrawLine(pen, cx - s / 3, cy - s / 3, cx + s / 2, cy - s / 3);
                g.DrawLine(pen, cx - s / 3, cy + s / 4, cx + s / 2, cy + s / 4);
                break;
            case "snooze":
            case "clock":
            case "time":
                g.DrawEllipse(pen, cx - s, cy - s, s * 2, s * 2);
                g.DrawLine(pen, cx, cy, cx, cy - s * 0.6f);
                g.DrawLine(pen, cx, cy, cx + s * 0.55f, cy + s * 0.25f);
                break;
            case "link":
            case "url":
            case "arrow":
                g.DrawLine(pen, cx - s, cy + s, cx + s, cy - s);
                g.DrawLine(pen, cx + s, cy - s, cx - s / 2, cy - s);
                g.DrawLine(pen, cx + s, cy - s, cx + s, cy + s / 2);
                break;
            case "star":
            case "fav":
                g.DrawLine(pen, cx, cy - s, cx + s, cy + s / 2);
                g.DrawLine(pen, cx + s, cy + s / 2, cx - s, cy + s / 2);
                g.DrawLine(pen, cx - s, cy + s / 2, cx, cy + s);
                g.DrawLine(pen, cx, cy + s, cx + s, cy - s);
                g.DrawLine(pen, cx - s, cy - s, cx + s, cy - s);
                break;
            case "tag":
                g.DrawLine(pen, cx - s, cy, cx, cy - s);
                g.DrawLine(pen, cx, cy - s, cx + s, cy - s);
                g.DrawLine(pen, cx + s, cy - s, cx + s, cy + s);
                g.DrawLine(pen, cx + s, cy + s, cx, cy + s);
                g.DrawLine(pen, cx, cy + s, cx - s, cy);
                break;
            case "bell":
            case "reminder":
                g.DrawEllipse(pen, cx - s / 2f, cy - s * 0.8f, s, s * 1.3f);
                g.DrawLine(pen, cx - s * 0.7f, cy + s * 0.4f, cx + s * 0.7f, cy + s * 0.4f);
                g.DrawLine(pen, cx, cy + s * 0.8f, cx + s * 0.3f, cy + s * 0.8f);
                break;
            default:
                g.FillEllipse(brush, cx - s / 2f, cy - s / 2f, s, s);
                break;
        }
    }
}
