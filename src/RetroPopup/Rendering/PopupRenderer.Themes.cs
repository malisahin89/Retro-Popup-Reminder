using System.Drawing;
using System.Drawing.Drawing2D;

namespace RetroPopup.Rendering;

public sealed partial class PopupRenderer
{
    private void DrawThemeBackground(Graphics g, Rectangle bounds, GraphicsPath path, int radius)
    {
        switch (_config.Theme)
        {
            case "Windows XP":
                DrawXpBackground(g, bounds, path);
                break;
            case "Windows Vista":
                DrawVistaBackground(g, bounds, path);
                break;
            case "Windows 7":
                DrawWin7Background(g, bounds, path);
                break;
            case "Windows 8":
                DrawWin8Background(g, bounds, path);
                break;
            case "Windows 10":
                DrawWin10Background(g, bounds, path);
                break;
            case "Glass Aero":
                DrawGlassBackground(g, bounds, path);
                break;
            case "Classic MSN":
            default:
                DrawClassicBackground(g, bounds, path);
                break;
        }
    }

    private void DrawThemeBorder(Graphics g, Rectangle card, int radius)
    {
        using GraphicsPath path = RoundedRect(card, radius);

        switch (_config.Theme)
        {
            case "Classic MSN":
            {
                using (var pen = new Pen(Color.FromArgb(240, 2, 20, 46), ScaleF(1.4f)))
                    g.DrawPath(pen, path);
                using (var pen = new Pen(Color.FromArgb(80, 180, 225, 255), 1f))
                using (var ip = RoundedRect(Rectangle.Inflate(card, -1, -1), Math.Max(1, radius - 1)))
                    g.DrawPath(pen, ip);
                break;
            }
            case "Windows XP":
            {
                using (var pen = new Pen(Color.FromArgb(255, 0, 58, 116), ScaleF(1.4f)))
                    g.DrawPath(pen, path);
                using (var pen = new Pen(Color.FromArgb(110, 255, 255, 255), 1f))
                using (var ip = RoundedRect(Rectangle.Inflate(card, -1, -1), Math.Max(1, radius - 1)))
                    g.DrawPath(pen, ip);
                break;
            }
            case "Windows Vista":
            case "Windows 7":
            case "Glass Aero":
            {
                using (var pen = new Pen(Color.FromArgb(130, 0, 10, 22), 1f))
                using (var op = RoundedRect(Rectangle.Inflate(card, 1, 1), radius + 1))
                    g.DrawPath(pen, op);
                Color edge = _config.Theme == "Glass Aero"
                    ? Color.FromArgb(215, 236, 244, 255)
                    : Color.FromArgb(205, 226, 246, 255);
                using (var pen = new Pen(edge, ScaleF(1.25f)))
                    g.DrawPath(pen, path);
                using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                using (var ip = RoundedRect(Rectangle.Inflate(card, -1, -1), Math.Max(1, radius - 1)))
                    g.DrawPath(pen, ip);
                break;
            }
            case "Windows 8":
            {
                using (var pen = new Pen(Color.FromArgb(255, 56, 56, 56), 1f))
                    g.DrawPath(pen, path);
                break;
            }
            case "Windows 10":
            {
                using (var pen = new Pen(Color.FromArgb(255, 222, 224, 230), 1f))
                    g.DrawPath(pen, path);
                using (var pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1f))
                using (var ip = RoundedRect(Rectangle.Inflate(card, -1, -1), Math.Max(1, radius - 1)))
                    g.DrawPath(pen, ip);
                break;
            }
        }
    }

    // ===== TEMA ARKA PLANLARI =====

    private void DrawClassicBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        // MSN Messenger 6/7 bildirimi: koyu mavi, parlak cam yüzey.
        Color c1 = Primary;
        Color c2 = Secondary;

        using (var lg = Grad(card, 90f,
            (0f, Mix(c1, Color.White, 0.24f)),
            (0.40f, c1),
            (1f, Mix(c2, Color.Black, 0.12f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Kesintisiz cam parlaması (sert çizgi/ban yok)
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(126, 255, 255, 255)),
            (0.28f, Color.FromArgb(44, 255, 255, 255)),
            (0.62f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Alt koyulaşma (derinlik)
        int vigH = (int)(card.Height * 0.42f);
        using (var lg = Grad(new Rectangle(card.X, card.Bottom - vigH, card.Width, vigH), 90f,
            (0f, Color.FromArgb(0, 0, 0, 0)),
            (1f, Color.FromArgb(95, 0, 6, 22))))
            g.FillRectangle(lg, card.X, card.Bottom - vigH, card.Width, vigH);

        // Sol üst diyagonal ışık
        using (var lg = Grad(card, 45f,
            (0f, Color.FromArgb(42, 255, 255, 255)),
            (0.45f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Sağ alt renk vurgusu
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(card.Right - card.Width * 0.55f, card.Bottom - card.Height * 0.65f,
                card.Width * 0.75f, card.Height * 1.1f);
            using var pg = new PathGradientBrush(p)
            {
                CenterColor = Color.FromArgb(38, Accent),
                SurroundColors = new[] { Color.FromArgb(0, Accent) }
            };
            g.FillPath(pg, p);
        }

        g.Restore(state);
    }

    private void DrawXpBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        // Luna gövdesi: açık, hafif mavi-gri zemin.
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(253, 254, 255)),
            (0.55f, Color.FromArgb(242, 247, 253)),
            (1f, Color.FromArgb(226, 237, 250))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Luna başlık çubuğu
        Rectangle header = new(card.X, card.Y, card.Width, Scale(52));
        using (var lg = Grad(header, 90f,
            (0f, Color.FromArgb(7, 72, 188)),
            (0.14f, Color.FromArgb(38, 122, 230)),
            (0.44f, Color.FromArgb(96, 170, 248)),
            (0.62f, Color.FromArgb(58, 136, 231)),
            (1f, Color.FromArgb(17, 82, 196))))
            g.FillRectangle(lg, header);

        // Başlık üstü ince ışık
        using (var lg = Grad(new Rectangle(header.X, header.Y, header.Width, Scale(3)), 90f,
            (0f, Color.FromArgb(200, 255, 255, 255)),
            (1f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, header.X, header.Y, header.Width, Scale(3));

        // Başlık alt kenarı
        using (var pen = new Pen(Color.FromArgb(255, 8, 58, 134), ScaleF(1.5f)))
            g.DrawLine(pen, header.X, header.Bottom - Scale(1), header.Right, header.Bottom - Scale(1));
        using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1f))
            g.DrawLine(pen, header.X, header.Bottom - Scale(2), header.Right, header.Bottom - Scale(2));

        // Gövde iç ışık (bevel)
        using (var pen = new Pen(Color.FromArgb(150, 255, 255, 255), 1f))
        {
            g.DrawLine(pen, card.X + 1, header.Bottom, card.X + 1, card.Bottom - 1);
            g.DrawLine(pen, card.Right - 1, header.Bottom, card.Right - 1, card.Bottom - 1);
        }
        using (var pen = new Pen(Color.FromArgb(80, 140, 166, 204), 1f))
            g.DrawLine(pen, card.X + 1, card.Bottom - 1, card.Right - 1, card.Bottom - 1);

        // Alt Luna şeridi (görev çubuğu hissi)
        Rectangle footer = new(card.X, card.Bottom - Scale(50), card.Width, Scale(50));
        using (var lg = Grad(footer, 90f,
            (0f, Color.FromArgb(78, 152, 238)),
            (0.10f, Color.FromArgb(36, 110, 208)),
            (0.55f, Color.FromArgb(22, 88, 186)),
            (1f, Color.FromArgb(10, 60, 152))))
            g.FillRectangle(lg, footer);
        using (var pen = new Pen(Color.FromArgb(170, 255, 255, 255), 1f))
            g.DrawLine(pen, footer.X, footer.Y, footer.Right, footer.Y);
        using (var pen = new Pen(Color.FromArgb(100, 0, 30, 92), 1f))
            g.DrawLine(pen, footer.X, footer.Y + 1, footer.Right, footer.Y + 1);

        // Şeridin üstünde hafif parlama
        using (var lg = Grad(new Rectangle(footer.X, footer.Y, footer.Width, Scale(14)), 90f,
            (0f, Color.FromArgb(70, 255, 255, 255)),
            (1f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, footer.X, footer.Y, footer.Width, Scale(14));

        g.Restore(state);
    }

    private void DrawVistaBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        // Vista Aero: koyu lacivert cam, güçlü beyaz parlama, cam çizgisi.
        int a = BlurEnabled ? 150 : 205;
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(a, 30, 86, 142)),
            (0.50f, Color.FromArgb(Math.Min(255, a + 18), 14, 54, 102)),
            (1f, Color.FromArgb(Math.Min(255, a + 30), 5, 24, 56))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Cyan renk yıkaması
        using (var lg = Grad(card, 45f,
            (0f, Color.FromArgb(68, 138, 218, 255)),
            (0.60f, Color.FromArgb(18, 80, 170, 230))))
            g.FillRectangle(lg, card);

        // Kesintisiz cam parlaması: üstten alta yumuşak geçiş, ortada çizgi yok
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(150, 255, 255, 255)),
            (0.24f, Color.FromArgb(72, 255, 255, 255)),
            (0.50f, Color.FromArgb(16, 255, 255, 255)),
            (0.72f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Alt yansıma (geniş ve yumuşak)
        using (var lg = Grad(card, 90f,
            (0.58f, Color.FromArgb(0, 255, 255, 255)),
            (0.86f, Color.FromArgb(34, 255, 255, 255)),
            (1f, Color.FromArgb(20, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Sol kenar ışığı
        using (var lg = Grad(new Rectangle(card.X, card.Y, Scale(28), card.Height), 0f,
            (0f, Color.FromArgb(52, 255, 255, 255)),
            (1f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card.X, card.Y, Scale(28), card.Height);

        // Alt köşe karartması (yumuşak geçişli)
        using (var lg = Grad(card, 90f,
            (0.70f, Color.FromArgb(0, 0, 0, 0)),
            (1f, Color.FromArgb(92, 0, 5, 16))))
            g.FillRectangle(lg, card);

        g.Restore(state);
    }

    private void DrawWin7Background(Graphics g, Rectangle card, GraphicsPath path)
    {
        // Windows 7 Aero: daha açık, canlı mavi cam; çift yansıma bandı.
        int a = BlurEnabled ? 165 : 215;
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(a, 58, 128, 196)),
            (0.45f, Color.FromArgb(Math.Min(255, a + 10), 26, 88, 158)),
            (1f, Color.FromArgb(Math.Min(255, a + 24), 10, 48, 108))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Mavi-beyaz renk yıkaması
        using (var lg = Grad(card, 35f,
            (0f, Color.FromArgb(72, 190, 232, 255)),
            (0.55f, Color.FromArgb(20, 90, 170, 235)),
            (1f, Color.FromArgb(10, 40, 110, 190))))
            g.FillRectangle(lg, card);

        // Kesintisiz cam parlaması: yumuşak geçiş, ortada çizgi/bant yok
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(172, 255, 255, 255)),
            (0.24f, Color.FromArgb(84, 255, 255, 255)),
            (0.50f, Color.FromArgb(18, 255, 255, 255)),
            (0.72f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Alt yumuşak yansıma
        using (var lg = Grad(card, 90f,
            (0.56f, Color.FromArgb(0, 255, 255, 255)),
            (0.86f, Color.FromArgb(34, 255, 255, 255)),
            (1f, Color.FromArgb(18, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Sol üst çapraz ışık
        using (var lg = Grad(card, 55f,
            (0f, Color.FromArgb(46, 255, 255, 255)),
            (0.42f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Alt karartma (yumuşak)
        using (var lg = Grad(card, 90f,
            (0.68f, Color.FromArgb(0, 0, 0, 0)),
            (1f, Color.FromArgb(90, 0, 8, 28))))
            g.FillRectangle(lg, card);

        g.Restore(state);
    }

    private void DrawGlassBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        // Glass Aero: nötr, dumanlı füme cam; gümüş yansımalar.
        int a = BlurEnabled ? 130 : 185;
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(a, 46, 62, 82)),
            (0.50f, Color.FromArgb(Math.Min(255, a + 14), 26, 38, 54)),
            (1f, Color.FromArgb(Math.Min(255, a + 28), 12, 20, 32))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Soğuk gümüş-mavi yıkama
        using (var lg = Grad(card, 40f,
            (0f, Color.FromArgb(60, 190, 215, 240)),
            (0.55f, Color.FromArgb(16, 120, 150, 190))))
            g.FillRectangle(lg, card);

        // Kesintisiz cam parlaması: yumuşak geçiş, ortada çizgi yok
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(162, 255, 255, 255)),
            (0.24f, Color.FromArgb(76, 255, 255, 255)),
            (0.50f, Color.FromArgb(16, 255, 255, 255)),
            (0.72f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Yumuşak diyagonal cam ışık bantları (keskin kenar yok)
        using (var lg = Grad(card, 55f,
            (0f, Color.FromArgb(0, 255, 255, 255)),
            (0.16f, Color.FromArgb(34, 255, 255, 255)),
            (0.32f, Color.FromArgb(6, 255, 255, 255)),
            (0.46f, Color.FromArgb(0, 255, 255, 255)),
            (0.60f, Color.FromArgb(22, 255, 255, 255)),
            (0.74f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Alt yumuşak yansıma
        using (var lg = Grad(card, 90f,
            (0.58f, Color.FromArgb(0, 255, 255, 255)),
            (0.86f, Color.FromArgb(34, 255, 255, 255)),
            (1f, Color.FromArgb(16, 255, 255, 255))))
            g.FillRectangle(lg, card);

        // Alt karartma (yumuşak)
        using (var lg = Grad(card, 90f,
            (0.68f, Color.FromArgb(0, 0, 0, 0)),
            (1f, Color.FromArgb(96, 0, 4, 12))))
            g.FillRectangle(lg, card);

        g.Restore(state);
    }

    private void DrawWin8Background(Graphics g, Rectangle card, GraphicsPath path)
    {
        // Windows 8: düz koyu karo, keskin köşeler, vurgu renkli ikon karosu.
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(255, 40, 40, 40)),
            (1f, Color.FromArgb(255, 26, 26, 26))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Üstte çok ince ışık
        using (var lg = Grad(new Rectangle(card.X, card.Y, card.Width, Scale(2)), 90f,
            (0f, Color.FromArgb(46, 255, 255, 255)),
            (1f, Color.FromArgb(0, 255, 255, 255))))
            g.FillRectangle(lg, card.X, card.Y, card.Width, Scale(2));

        // Başlık altı ince ayırıcı
        int sepY = card.Y + Scale(52);
        using (var pen = new Pen(Color.FromArgb(255, 60, 60, 60), 1f))
            g.DrawLine(pen, card.X + Scale(14), sepY, card.Right - Scale(14), sepY);

        g.Restore(state);
    }

    private void DrawWin10Background(Graphics g, Rectangle card, GraphicsPath path)
    {
        // Windows 10: açık, yumuşak Fluent yüzeyi.
        using (var lg = Grad(card, 90f,
            (0f, Color.FromArgb(254, 254, 255)),
            (0.60f, Color.FromArgb(249, 250, 252)),
            (1f, Color.FromArgb(243, 245, 248))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Sol üstte hafif vurgu tonu (mica hissi)
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(card.X - card.Width * 0.35f, card.Y - card.Height * 0.9f,
                card.Width * 1.1f, card.Height * 1.7f);
            using var pg = new PathGradientBrush(p)
            {
                CenterColor = Color.FromArgb(18, Accent),
                SurroundColors = new[] { Color.FromArgb(0, Accent) }
            };
            g.FillPath(pg, p);
        }

        // Başlık altı ayırıcı
        int sepY = card.Y + Scale(52);
        using (var pen = new Pen(Color.FromArgb(255, 236, 237, 241), 1f))
            g.DrawLine(pen, card.X + Scale(16), sepY, card.Right - Scale(16), sepY);

        g.Restore(state);
    }

    // ===== İÇERİK =====

    private readonly record struct TextPalette(
        Color Title, Color Name, Color Message, Color Button, Color CloseGlyph, bool Shadow);

    private TextPalette GetPalette()
    {
        Color text = ParseColor(_config.ColorText, Color.White);
        Color msg = ParseColor(_config.ColorMessage, Color.FromArgb(212, 232, 255));

        return _config.Theme switch
        {
            "Windows XP" => new TextPalette(
                Color.White, Color.FromArgb(16, 46, 96), Color.FromArgb(56, 74, 104),
                Color.White, Color.White, true),
            "Windows Vista" => new TextPalette(
                ParseColor(_config.ColorText, Color.White), ParseColor(_config.ColorText, Color.White),
                ParseColor(_config.ColorMessage, Color.FromArgb(226, 242, 255)),
                Color.White, Color.White, true),
            "Windows 7" => new TextPalette(
                ParseColor(_config.ColorText, Color.White), ParseColor(_config.ColorText, Color.White),
                ParseColor(_config.ColorMessage, Color.FromArgb(230, 244, 255)),
                Color.White, Color.White, true),
            "Glass Aero" => new TextPalette(
                ParseColor(_config.ColorText, Color.White), ParseColor(_config.ColorText, Color.White),
                ParseColor(_config.ColorMessage, Color.FromArgb(224, 234, 246)),
                Color.White, Color.White, true),
            "Windows 8" => new TextPalette(
                Mix(Accent, Color.White, 0.35f), ParseColor(_config.ColorText, Color.White),
                ParseColor(_config.ColorMessage, Color.FromArgb(204, 204, 204)),
                Color.White, Color.White, false),
            "Windows 10" => new TextPalette(
                ParseColor(_config.ColorText, Color.FromArgb(28, 32, 38)),
                ParseColor(_config.ColorText, Color.FromArgb(28, 32, 38)),
                ParseColor(_config.ColorMessage, Color.FromArgb(92, 100, 112)),
                Color.White, Color.White, false),
            _ => new TextPalette(
                text, text, msg, text, Color.White, true),
        };
    }
}
