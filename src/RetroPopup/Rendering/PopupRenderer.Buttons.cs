using System.Drawing;
using System.Drawing.Drawing2D;

namespace RetroPopup.Rendering;

public sealed partial class PopupRenderer
{
    // ===== KAPATMA DÜĞMESİ =====

    private void DrawCloseButton(Graphics g, Rectangle r, bool hover, TextPalette pal)
    {
        switch (_config.Theme)
        {
            case "Windows XP":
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
                    g.DrawPath(pen, RoundedRect(Rectangle.Inflate(box, 1, 1), rad + 1));
                DrawCross(g, box, Color.White, 2.1f, 0.30f);
                break;
            }
            case "Windows 8":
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
            case "Windows 10":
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
            case "Windows Vista":
            case "Windows 7":
            case "Glass Aero":
            case "Classic MSN":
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

    private void DrawActionButton(Graphics g, Rectangle b, bool hover, TextPalette pal, string text)
    {
        switch (_config.Theme)
        {
            case "Windows XP":
            {
                int rad = Math.Max(2, Scale(5));
                using GraphicsPath p = RoundedRect(b, rad);
                using (var sh = new SolidBrush(Color.FromArgb(60, 0, 20, 60)))
                    g.FillPath(sh, RoundedRect(new Rectangle(b.X, b.Y + Scale(1), b.Width, b.Height), rad));
                using (var lg = Grad(b, 90f,
                    (0f, hover ? Color.FromArgb(134, 196, 255) : Color.FromArgb(110, 178, 248)),
                    (0.48f, hover ? Color.FromArgb(70, 146, 238) : Color.FromArgb(46, 122, 224)),
                    (0.52f, hover ? Color.FromArgb(42, 116, 214) : Color.FromArgb(26, 98, 198)),
                    (1f, hover ? Color.FromArgb(24, 90, 184) : Color.FromArgb(16, 72, 166))))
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
                    g.DrawPath(pen, RoundedRect(Rectangle.Inflate(b, -1, -1), Math.Max(1, rad - 1)));
                DrawButtonText(g, b, pal, true, text);
                break;
            }
            case "Windows 8":
            {
                Color fill = hover ? Lighten(Primary, 18) : Primary;
                using GraphicsPath p = RoundedRect(b, Scale(2));
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, p);
                using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                    g.DrawLine(pen, b.X + 2, b.Y + 1, b.Right - 2, b.Y + 1);
                DrawButtonText(g, b, pal, false, text);
                break;
            }
            case "Windows 10":
            {
                Color fill = hover ? Lighten(Primary, 14) : Primary;
                int rad = Math.Max(2, Scale(4));
                using GraphicsPath p = RoundedRect(b, rad);
                using (var sh = new SolidBrush(Color.FromArgb(34, 0, 20, 50)))
                    g.FillPath(sh, RoundedRect(new Rectangle(b.X, b.Y + Scale(1), b.Width, b.Height), rad));
                using (var br = new SolidBrush(fill))
                    g.FillPath(br, p);
                using (var pen = new Pen(Color.FromArgb(255, Lighten(fill, 28)), 1f))
                    g.DrawPath(pen, p);
                DrawButtonText(g, b, pal, false, text);
                break;
            }
            case "Windows Vista":
            case "Windows 7":
            case "Glass Aero":
            {
                // Aero cam düğmesi
                int rad = Math.Max(2, Scale(5));
                using GraphicsPath p = RoundedRect(b, rad);
                using (var sh = new SolidBrush(Color.FromArgb(45, 0, 8, 22)))
                    g.FillPath(sh, RoundedRect(new Rectangle(b.X, b.Y + Scale(1), b.Width, b.Height), rad));
                using (var lg = Grad(b, 90f,
                    (0f, Color.FromArgb(hover ? 215 : 180, 240, 250, 255)),
                    (0.48f, Color.FromArgb(hover ? 185 : 150, 156, 208, 246)),
                    (0.52f, Color.FromArgb(hover ? 165 : 130, 92, 160, 224)),
                    (1f, Color.FromArgb(hover ? 190 : 155, 52, 118, 186))))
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
                    g.DrawPath(pen, RoundedRect(Rectangle.Inflate(b, 1, 1), rad + 1));
                DrawButtonText(g, b, pal, true, text);
                break;
            }
            default: // Classic MSN
            {
                int rad = Math.Max(2, Scale(7));
                using GraphicsPath p = RoundedRect(b, rad);
                using (var sh = new SolidBrush(Color.FromArgb(70, 0, 8, 28)))
                    g.FillPath(sh, RoundedRect(new Rectangle(b.X, b.Y + Scale(1), b.Width, b.Height), rad));

                Color top = hover ? Lighten(Primary, 18) : Primary;
                Color bottom = hover ? Lighten(Secondary, 12) : Secondary;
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
                    g.DrawPath(pen, RoundedRect(Rectangle.Inflate(b, -1, -1), Math.Max(1, rad - 1)));

                DrawButtonText(g, b, pal, true, text);
                break;
            }
        }
    }

    private void DrawButtonText(Graphics g, Rectangle b, TextPalette pal, bool shadow, string text)
    {
        string family = _config.Theme is "Windows XP" or "Classic MSN"
            ? PickFont("Tahoma", "Segoe UI")
            : PickFont("Segoe UI Semibold", "Segoe UI");
        using Font font = new(family, ScaleFont(_config.FontSizeButton), FontStyle.Bold);
        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap
        };
        DrawText(g, text ?? string.Empty, font, pal.Button,
            new RectangleF(b.X + Scale(8), b.Y, b.Width - Scale(16), b.Height), sf, shadow);
    }
}
