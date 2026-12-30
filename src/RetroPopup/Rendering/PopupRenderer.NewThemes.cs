using System.Drawing;
using System.Drawing.Drawing2D;
using RetroPopup.Models;

namespace RetroPopup.Rendering;

/// <summary>
/// Sonradan eklenen temalar: Windows 95/98, Windows 11, Koyu, Terminal, Neon,
/// Yapışkan Not, Piksel (8-bit) ve Gün Batımı. Her biri kendi şekil dilini taşır.
/// </summary>
public sealed partial class PopupRenderer
{
    /// <summary>Temaya özgü yazı tipi; yoksa null (varsayılan seçim kullanılır).</summary>
    private string? ThemeFontFamily() => _config.Theme switch
    {
        ThemeCatalog.Terminal or ThemeCatalog.Pixel => PickFont("Consolas", "Courier New"),
        ThemeCatalog.StickyNote => PickFont("Segoe Print", "Comic Sans MS", "Segoe UI"),
        ThemeCatalog.Windows95 => PickFont("Tahoma", "Segoe UI"),
        ThemeCatalog.Minecraft => PickFont("Consolas", "Courier New"),
        ThemeCatalog.Cs2 => PickFont("Bahnschrift", "Segoe UI Semibold", "Segoe UI"),
        ThemeCatalog.Pubg => PickFont("Bahnschrift Condensed", "Bahnschrift", "Segoe UI"),
        ThemeCatalog.Dota2 => PickFont("Palatino Linotype", "Georgia", "Times New Roman"),
        ThemeCatalog.Metin2 => PickFont("Georgia", "Palatino Linotype", "Times New Roman"),
        ThemeCatalog.Fortnite => PickFont("Segoe UI Black", "Bahnschrift", "Segoe UI Semibold"),
        _ => ExtraFont(),
    };

    private bool UsesSharpCorners =>
        _config.Theme is ThemeCatalog.Windows95 or ThemeCatalog.Terminal or ThemeCatalog.Pixel
            or ThemeCatalog.Minecraft or ThemeCatalog.Cs2 or ThemeCatalog.Pubg
        || XS is { Sharp: true };

    private Color ColSecondary(Color fallback) => ParseColor(_config.ColorSecondary, fallback);

    // ===== ARKA PLANLAR =====

    private void DrawWin95Background(Graphics g, Rectangle card, GraphicsPath path)
    {
        using (var b = new SolidBrush(ColSecondary(Color.FromArgb(192, 192, 192))))
            g.FillPath(b, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);
        var header = new Rectangle(card.X + Scale(4), card.Y + Scale(4), card.Width - Scale(8), Scale(44));
        using (var lg = Grad(header, 0f,
            (0f, Primary),
            (1f, Color.FromArgb(16, 132, 208))))
            g.FillRectangle(lg, header);
        g.Restore(state);
    }

    private void DrawWin11Background(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color outer = ColSecondary(Color.FromArgb(243, 243, 243));
        using (var lg = Grad(card, 90f, (0f, Lighten(outer, 4)), (1f, Mix(outer, Color.Black, 0.04f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Üstte hafif vurgu tonu (mica)
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(card.X - card.Width * 0.3f, card.Y - card.Height * 0.8f, card.Width * 1.1f, card.Height * 1.5f);
            using var pg = new PathGradientBrush(p)
            {
                CenterColor = Color.FromArgb(34, Accent),
                SurroundColors = new[] { Color.FromArgb(0, Accent) },
            };
            g.FillPath(pg, p);
        }

        // Katmanlı iç panel (Windows 11 kart düzeni)
        var inner = new Rectangle(card.X + Scale(10), card.Y + Scale(48), card.Width - Scale(20), card.Height - Scale(53));
        using (GraphicsPath ip = RoundedRect(inner, Math.Max(2, Scale(8))))
        {
            using (var sb = new SolidBrush(Color.FromArgb(250, 255, 255, 255)))
                g.FillPath(sb, ip);
            using var pen = new Pen(Color.FromArgb(255, 229, 229, 229), 1f);
            g.DrawPath(pen, ip);
        }
        g.Restore(state);
    }

    private void DrawDarkBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color baseColor = ColSecondary(Color.FromArgb(32, 33, 36));
        using (var lg = Grad(card, 90f,
            (0f, Lighten(baseColor, 14)),
            (1f, Mix(baseColor, Color.Black, 0.18f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Sol vurgu şeridi
        using (var ab = new SolidBrush(Accent))
            g.FillRectangle(ab, card.X, card.Y + Scale(14), Scale(4), card.Height - Scale(28));

        // Üst ince ışık ve başlık ayırıcı
        using (var pen = new Pen(Color.FromArgb(28, 255, 255, 255), 1f))
            g.DrawLine(pen, card.X + 2, card.Y + 1, card.Right - 2, card.Y + 1);
        int sepY = card.Y + Scale(52);
        using (var pen = new Pen(Color.FromArgb(255, 58, 61, 66), 1f))
            g.DrawLine(pen, card.X + Scale(16), sepY, card.Right - Scale(16), sepY);
        g.Restore(state);
    }

    private void DrawTerminalBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        using (var b = new SolidBrush(ColSecondary(Color.FromArgb(5, 10, 5))))
            g.FillPath(b, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Üstte yeşil ekran parıltısı
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(40, Primary)),
            (0.45f, Color.FromArgb(0, Primary))))
            g.FillRectangle(lg, card);

        // CRT tarama çizgileri
        using (var pen = new Pen(Color.FromArgb(26, 0, 0, 0), 1f))
            for (int y = card.Y; y < card.Bottom; y += Math.Max(2, Scale(3)))
                g.DrawLine(pen, card.X, y, card.Right, y);

        // Başlık ayırıcı (kesikli)
        using (var pen = new Pen(Color.FromArgb(150, Primary), 1f) { DashStyle = DashStyle.Dash })
            g.DrawLine(pen, card.X + Scale(12), card.Y + Scale(52), card.Right - Scale(12), card.Y + Scale(52));
        g.Restore(state);
    }

    private void DrawNeonBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color baseColor = ColSecondary(Color.FromArgb(20, 10, 42));
        using (var lg = Grad(card, 90f,
            (0f, Lighten(baseColor, 14)),
            (1f, Mix(baseColor, Color.Black, 0.35f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Retro ızgara
        int step = Math.Max(8, Scale(22));
        using (var pen = new Pen(Color.FromArgb(22, Accent), 1f))
        {
            for (int x = card.X; x < card.Right; x += step) g.DrawLine(pen, x, card.Y, x, card.Bottom);
            for (int y = card.Y; y < card.Bottom; y += step) g.DrawLine(pen, card.X, y, card.Right, y);
        }

        // Pembe köşe parlaması
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(card.Right - card.Width * 0.6f, card.Bottom - card.Height * 0.9f, card.Width * 0.9f, card.Height * 1.3f);
            using var pg = new PathGradientBrush(p)
            {
                CenterColor = Color.FromArgb(70, Primary),
                SurroundColors = new[] { Color.FromArgb(0, Primary) },
            };
            g.FillPath(pg, p);
        }
        g.Restore(state);
    }

    private void DrawStickyBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color paper = ColSecondary(Color.FromArgb(255, 243, 168));
        using (var lg = Grad(card, 90f,
            (0f, Lighten(paper, 6)),
            (1f, Mix(paper, Primary, 0.30f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Hafif çizgili defter kâğıdı
        using (var pen = new Pen(Color.FromArgb(34, 160, 120, 0), 1f))
            for (int y = card.Y + Scale(60); y < card.Bottom - Scale(52); y += Math.Max(8, Scale(22)))
                g.DrawLine(pen, card.X + Scale(14), y, card.Right - Scale(14), y);
        g.Restore(state);
    }

    private void DrawPixelBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        using (var b = new SolidBrush(ColSecondary(Color.FromArgb(26, 26, 46))))
            g.FillPath(b, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        int px = Math.Max(3, Scale(4));
        var header = new Rectangle(card.X, card.Y, card.Width, Scale(50));
        using (var b = new SolidBrush(Primary))
            g.FillRectangle(b, header);

        // Başlık şeridinde dama (dither) deseni
        using (var b = new SolidBrush(Color.FromArgb(46, 255, 255, 255)))
            for (int y = header.Y; y < header.Bottom - px; y += px * 2)
                for (int x = header.X + ((y / px) % 2 == 0 ? 0 : px); x < header.Right; x += px * 2)
                    g.FillRectangle(b, x, y, px, px);
        using (var b = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
            g.FillRectangle(b, header.X, header.Bottom - px, header.Width, px);
        g.Restore(state);
    }

    private void DrawSunsetBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        using (var lg = Grad(card, 60f,
            (0f, Primary),
            (0.55f, Mix(Primary, ColSecondary(Color.FromArgb(123, 47, 247)), 0.55f)),
            (1f, ColSecondary(Color.FromArgb(123, 47, 247)))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Alçak güneş ve ufuk çizgileri
        int sun = (int)(card.Height * 0.95f);
        var sunRect = new Rectangle(card.Right - (int)(sun * 0.8f), card.Bottom - (int)(sun * 0.55f), sun, sun);
        using (var sb = new SolidBrush(Color.FromArgb(120, Accent)))
            g.FillEllipse(sb, sunRect);
        using (var pen = new Pen(Color.FromArgb(46, 255, 255, 255), Math.Max(1f, ScaleF(2f))))
            for (int i = 0; i < 4; i++)
            {
                int y = card.Bottom - Scale(14) - i * Scale(7);
                g.DrawLine(pen, card.X, y, card.Right, y);
            }

        // Üstte yumuşak cam parlaması
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(70, 255, 255, 255)),
            (0.4f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card);
        g.Restore(state);
    }

    // ===== KENARLIKLAR =====

    private void DrawSimpleBorder(Graphics g, GraphicsPath path, Color color)
    {
        using var pen = new Pen(color, 1f);
        g.DrawPath(pen, path);
    }

    private void DrawWin95Border(Graphics g, Rectangle card)
    {
        Rectangle r = new(card.X, card.Y, card.Width - 1, card.Height - 1);
        Color white = Color.White, light = Color.FromArgb(223, 223, 223);
        Color gray = Color.FromArgb(128, 128, 128), black = Color.FromArgb(10, 10, 10);
        void Bevel(Rectangle rc, Color tl, Color br)
        {
            using var pTl = new Pen(tl, 1f);
            using var pBr = new Pen(br, 1f);
            g.DrawLine(pTl, rc.Left, rc.Top, rc.Right, rc.Top);
            g.DrawLine(pTl, rc.Left, rc.Top, rc.Left, rc.Bottom);
            g.DrawLine(pBr, rc.Left, rc.Bottom, rc.Right, rc.Bottom);
            g.DrawLine(pBr, rc.Right, rc.Top, rc.Right, rc.Bottom);
        }
        var oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        Bevel(r, white, black);
        Bevel(Rectangle.Inflate(r, -1, -1), light, gray);
        g.SmoothingMode = oldMode;
    }

    private void DrawTerminalBorder(Graphics g, Rectangle card)
    {
        // Dış parıltı + ince çift çerçeve
        for (int i = 3; i >= 1; i--)
        {
            using var glow = new Pen(Color.FromArgb(16 + (4 - i) * 6, Primary), i * 2f);
            g.DrawRectangle(glow, card.X, card.Y, card.Width - 1, card.Height - 1);
        }
        using var pen = new Pen(Primary, 1f);
        g.DrawRectangle(pen, card.X, card.Y, card.Width - 1, card.Height - 1);
        using var inner = new Pen(Color.FromArgb(90, Primary), 1f);
        g.DrawRectangle(inner, card.X + 3, card.Y + 3, card.Width - 7, card.Height - 7);
    }

    private void DrawNeonBorder(Graphics g, Rectangle card, int radius)
    {
        for (int i = 4; i >= 1; i--)
        {
            using var gp = RoundedRect(card, radius);
            using var glow = new Pen(Color.FromArgb(22 + (5 - i) * 10, Accent), i * 2.2f) { LineJoin = LineJoin.Round };
            g.DrawPath(glow, gp);
        }
        using var path = RoundedRect(card, radius);
        using var core = new Pen(Color.FromArgb(235, Lighten(Accent, 40)), 1.4f);
        g.DrawPath(core, path);

        // Alt kenarda pembe neon şerit
        int y = card.Bottom - Scale(3);
        using var pink = new Pen(Color.FromArgb(220, Primary), Math.Max(2f, ScaleF(2.4f))) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(pink, card.X + radius, y, card.Right - radius, y);
    }

    private void DrawStickyBorder(Graphics g, Rectangle card, GraphicsPath path)
    {
        using (var pen = new Pen(Color.FromArgb(150, ParseColor(_config.ColorBorder, Color.FromArgb(212, 177, 6))), 1f))
            g.DrawPath(pen, path);

        // Sağ alt köşe kıvrımı
        int fold = Math.Max(10, Scale(26));
        var pts = new[]
        {
            new Point(card.Right - fold, card.Bottom),
            new Point(card.Right, card.Bottom - fold),
            new Point(card.Right - fold, card.Bottom - fold),
        };
        using (var fb = new SolidBrush(Color.FromArgb(235, 232, 190, 60)))
            g.FillPolygon(fb, pts);
        using (var pen = new Pen(Color.FromArgb(120, 140, 100, 0), 1f))
            g.DrawPolygon(pen, pts);

        // Üstte yarı saydam bant
        int tw = Math.Max(30, Scale(54)), th = Math.Max(10, Scale(14));
        var tape = new Rectangle(card.X + (card.Width - tw) / 2, card.Y - th / 2, tw, th);
        using (var tb = new SolidBrush(Color.FromArgb(150, 220, 220, 205)))
            g.FillRectangle(tb, tape);
        using (var pen = new Pen(Color.FromArgb(110, 120, 120, 100), 1f))
            g.DrawRectangle(pen, tape);
    }

    private void DrawPixelBorder(Graphics g, Rectangle card)
    {
        int px = Math.Max(3, Scale(4));
        Color c = ParseColor(_config.ColorBorder, Color.White);
        using var b = new SolidBrush(c);
        // Köşeleri basamaklı kalın çerçeve (her kenar iki piksel kalınlığında)
        int w = card.Width, h = card.Height;
        g.FillRectangle(b, card.X + px, card.Y, w - px * 2, px);
        g.FillRectangle(b, card.X + px, card.Bottom - px, w - px * 2, px);
        g.FillRectangle(b, card.X, card.Y + px, px, h - px * 2);
        g.FillRectangle(b, card.Right - px, card.Y + px, px, h - px * 2);
        g.FillRectangle(b, card.X + px, card.Y + px, px, px);
        g.FillRectangle(b, card.Right - px * 2, card.Y + px, px, px);
        g.FillRectangle(b, card.X + px, card.Bottom - px * 2, px, px);
        g.FillRectangle(b, card.Right - px * 2, card.Bottom - px * 2, px, px);
        // Üstte dış gölge çizgisi için iç koyu halka
        using var inner = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
        g.FillRectangle(inner, card.X + px * 2, card.Y + px, w - px * 4, Math.Max(1, px / 2));
    }

    // ===== KAPATMA DÜĞMESİ =====

    private bool DrawExtraCloseButton(Graphics g, Rectangle r, bool hover, TextPalette pal)
    {
        switch (_config.Theme)
        {
            case ThemeCatalog.Windows95:
            {
                var box = Rectangle.Inflate(r, -Scale(2), -Scale(2));
                DrawBevelButton(g, box, hover);
                DrawCross(g, box, Color.Black, 1.8f, 0.28f);
                return true;
            }
            case ThemeCatalog.Windows11:
            {
                if (hover) FillRoundedOwned(g, Brush(Color.FromArgb(255, 230, 230, 230)), r, Math.Max(2, Scale(4)));
                DrawCross(g, r, Color.FromArgb(60, 60, 60), 1.5f, 0.32f);
                return true;
            }
            case ThemeCatalog.Dark:
            {
                if (hover) FillRoundedOwned(g, Brush(Color.FromArgb(255, 196, 43, 28)), r, Math.Max(2, Scale(4)));
                DrawCross(g, r, hover ? Color.White : Color.FromArgb(200, 204, 210), 1.6f, 0.32f);
                return true;
            }
            case ThemeCatalog.Terminal:
            {
                using var pen = new Pen(Primary, 1f);
                if (hover) FillRoundedOwned(g, Brush(Color.FromArgb(70, Primary)), r, 0);
                g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
                DrawCross(g, r, Primary, 1.6f, 0.30f);
                return true;
            }
            case ThemeCatalog.Neon:
            {
                if (hover)
                    for (int i = 3; i >= 1; i--)
                    {
                        using var glow = new Pen(Color.FromArgb(40, Accent), i * 2.5f);
                        g.DrawEllipse(glow, Rectangle.Inflate(r, -Scale(2), -Scale(2)));
                    }
                DrawCross(g, r, hover ? Color.White : Accent, 1.9f, 0.30f);
                return true;
            }
            case ThemeCatalog.StickyNote:
            {
                DrawCross(g, r, hover ? Color.FromArgb(180, 40, 20) : Color.FromArgb(90, 74, 0), 2.0f, 0.30f);
                return true;
            }
            case ThemeCatalog.Pixel:
            {
                int px = Math.Max(3, Scale(4));
                Color c = hover ? Accent : Color.White;
                using var b = new SolidBrush(c);
                int n = Math.Max(3, r.Width / px - 1);
                int ox = r.X + (r.Width - n * px) / 2, oy = r.Y + (r.Height - n * px) / 2;
                for (int i = 0; i < n; i++)
                {
                    g.FillRectangle(b, ox + i * px, oy + i * px, px, px);
                    g.FillRectangle(b, ox + (n - 1 - i) * px, oy + i * px, px, px);
                }
                return true;
            }
            case ThemeCatalog.Sunset:
            {
                if (hover) FillRoundedOwned(g, Brush(Color.FromArgb(70, 255, 255, 255)), r, Math.Max(2, r.Width / 2));
                DrawCross(g, r, Color.White, 1.8f, 0.32f);
                return true;
            }
        }
        return DrawGameCloseButton(g, r, hover, pal);
    }

    private static SolidBrush Brush(Color c) => new(c);

    private void FillRoundedOwned(Graphics g, SolidBrush brush, Rectangle r, int radius)
    {
        using (brush)
        using (GraphicsPath p = RoundedRect(r, radius))
            g.FillPath(brush, p);
    }

    private void DrawBevelButton(Graphics g, Rectangle b, bool pressed)
    {
        var oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        using (var fill = new SolidBrush(Color.FromArgb(192, 192, 192)))
            g.FillRectangle(fill, b);
        Rectangle r = new(b.X, b.Y, b.Width - 1, b.Height - 1);
        Color tl = pressed ? Color.FromArgb(10, 10, 10) : Color.White;
        Color br = pressed ? Color.White : Color.FromArgb(10, 10, 10);
        Color tl2 = pressed ? Color.FromArgb(128, 128, 128) : Color.FromArgb(223, 223, 223);
        Color br2 = pressed ? Color.FromArgb(223, 223, 223) : Color.FromArgb(128, 128, 128);
        void Edge(Rectangle rc, Color a, Color c)
        {
            using var pa = new Pen(a, 1f);
            using var pc = new Pen(c, 1f);
            g.DrawLine(pa, rc.Left, rc.Top, rc.Right, rc.Top);
            g.DrawLine(pa, rc.Left, rc.Top, rc.Left, rc.Bottom);
            g.DrawLine(pc, rc.Left, rc.Bottom, rc.Right, rc.Bottom);
            g.DrawLine(pc, rc.Right, rc.Top, rc.Right, rc.Bottom);
        }
        Edge(r, tl, br);
        Edge(Rectangle.Inflate(r, -1, -1), tl2, br2);
        g.SmoothingMode = oldMode;
    }

    // ===== EYLEM DÜĞMESİ =====

    private bool DrawExtraActionButton(Graphics g, Rectangle b, bool hover, TextPalette pal, string text,
        Color? effectiveAccent, string? icon)
    {
        Color primary = effectiveAccent ?? Primary;
        Color accent = effectiveAccent ?? Accent;
        switch (_config.Theme)
        {
            case ThemeCatalog.Windows95:
            {
                DrawBevelButton(g, b, hover);
                DrawButtonText(g, b, pal, false, text, icon);
                return true;
            }
            case ThemeCatalog.Windows11:
            {
                Color fill = hover ? Lighten(primary, 16) : primary;
                int rad = Math.Max(2, Scale(5));
                using (var br = new SolidBrush(fill)) FillRoundedBrush(g, br, b, rad);
                using (var pen = new Pen(Color.FromArgb(60, 0, 0, 0), 1f)) DrawRounded(g, pen, b, rad);
                DrawButtonText(g, b, pal, false, text, icon);
                return true;
            }
            case ThemeCatalog.Dark:
            {
                Color fill = hover ? Lighten(primary, 22) : primary;
                int rad = Math.Max(2, Scale(6));
                using (var br = new SolidBrush(fill)) FillRoundedBrush(g, br, b, rad);
                using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 1f)) DrawRounded(g, pen, b, rad);
                DrawButtonText(g, b, pal, false, text, icon);
                return true;
            }
            case ThemeCatalog.Terminal:
            {
                Color green = effectiveAccent ?? Primary;
                if (hover) using (var br = new SolidBrush(Color.FromArgb(70, green))) g.FillRectangle(br, b);
                using (var pen = new Pen(green, 1f)) g.DrawRectangle(pen, b.X, b.Y, b.Width - 1, b.Height - 1);
                DrawButtonText(g, b, pal, false, "[ " + text + " ]", icon);
                return true;
            }
            case ThemeCatalog.Neon:
            {
                int rad = Math.Max(2, Scale(8));
                Color edge = effectiveAccent ?? Accent;
                using (var br = new SolidBrush(hover ? Color.FromArgb(120, Primary) : Color.FromArgb(70, Primary)))
                    FillRoundedBrush(g, br, b, rad);
                for (int i = 3; i >= 1; i--)
                    using (var glow = new Pen(Color.FromArgb(hover ? 50 : 28, edge), i * 2f))
                        DrawRounded(g, glow, b, rad);
                using (var pen = new Pen(Lighten(edge, 30), 1.2f)) DrawRounded(g, pen, b, rad);
                DrawButtonText(g, b, pal, true, text, icon);
                return true;
            }
            case ThemeCatalog.StickyNote:
            {
                Color fill = hover ? Lighten(accent, 24) : accent;
                int rad = Math.Max(2, Scale(3));
                var shadow = new Rectangle(b.X + Scale(2), b.Y + Scale(2), b.Width, b.Height);
                using (var sb = new SolidBrush(Color.FromArgb(60, 120, 90, 0))) FillRoundedBrush(g, sb, shadow, rad);
                using (var br = new SolidBrush(fill)) FillRoundedBrush(g, br, b, rad);
                using (var pen = new Pen(Color.FromArgb(150, 140, 100, 0), 1f)) DrawRounded(g, pen, b, rad);
                DrawButtonText(g, b, pal, false, text, icon);
                return true;
            }
            case ThemeCatalog.Pixel:
            {
                int px = Math.Max(2, Scale(3));
                Color fill = hover ? Lighten(accent, 30) : accent;
                var shadow = new Rectangle(b.X + px, b.Y + px, b.Width, b.Height);
                using (var sb = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.FillRectangle(sb, shadow);
                using (var br = new SolidBrush(fill))
                {
                    g.FillRectangle(br, b.X + px, b.Y, b.Width - px * 2, b.Height);
                    g.FillRectangle(br, b.X, b.Y + px, b.Width, b.Height - px * 2);
                }
                using (var hi = new SolidBrush(Color.FromArgb(110, 255, 255, 255)))
                    g.FillRectangle(hi, b.X + px, b.Y, b.Width - px * 2, Math.Max(1, px / 2 + 1));
                DrawButtonText(g, b, pal, false, text, icon);
                return true;
            }
            case ThemeCatalog.Sunset:
            {
                int rad = Math.Max(2, b.Height / 2);
                using (var br = new SolidBrush(Color.FromArgb(hover ? 110 : 62, 255, 255, 255)))
                    FillRoundedBrush(g, br, b, rad);
                using (var pen = new Pen(Color.FromArgb(hover ? 235 : 170, 255, 255, 255), 1.2f))
                    DrawRounded(g, pen, b, rad);
                DrawButtonText(g, b, pal, true, text, icon);
                return true;
            }
        }
        return DrawGameActionButton(g, b, hover, pal, text, effectiveAccent, icon);
    }

    private static void FillRoundedBrush(Graphics g, Brush brush, Rectangle r, int radius)
    {
        using GraphicsPath p = RoundedRect(r, radius);
        g.FillPath(brush, p);
    }
}
