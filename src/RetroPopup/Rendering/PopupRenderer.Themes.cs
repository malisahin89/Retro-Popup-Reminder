using System.Drawing;
using RetroPopup.Models;
using System.Drawing.Drawing2D;

namespace RetroPopup.Rendering;

public sealed partial class PopupRenderer
{
    private void DrawThemeBackground(Graphics g, Rectangle bounds, GraphicsPath path, int radius)
    {
        if (XS is { } xs) { DrawExtraBackground(g, bounds, path, xs); return; }
        switch (_config.Theme)
        {
            case ThemeCatalog.WindowsXp:
                DrawXpBackground(g, bounds, path);
                break;
            case ThemeCatalog.WindowsVista:
                DrawVistaBackground(g, bounds, path);
                break;
            case ThemeCatalog.Windows7:
                DrawWin7Background(g, bounds, path);
                break;
            case ThemeCatalog.Windows8:
                DrawWin8Background(g, bounds, path);
                break;
            case ThemeCatalog.Windows10:
                DrawWin10Background(g, bounds, path);
                break;
            case ThemeCatalog.GlassAero:
                DrawGlassBackground(g, bounds, path);
                break;
            case ThemeCatalog.Windows95:
                DrawWin95Background(g, bounds, path);
                break;
            case ThemeCatalog.Windows11:
                DrawWin11Background(g, bounds, path);
                break;
            case ThemeCatalog.Dark:
                DrawDarkBackground(g, bounds, path);
                break;
            case ThemeCatalog.Terminal:
                DrawTerminalBackground(g, bounds, path);
                break;
            case ThemeCatalog.Neon:
                DrawNeonBackground(g, bounds, path);
                break;
            case ThemeCatalog.StickyNote:
                DrawStickyBackground(g, bounds, path);
                break;
            case ThemeCatalog.Pixel:
                DrawPixelBackground(g, bounds, path);
                break;
            case ThemeCatalog.Sunset:
                DrawSunsetBackground(g, bounds, path);
                break;
            case ThemeCatalog.Minecraft:
                DrawMinecraftBackground(g, bounds, path);
                break;
            case ThemeCatalog.Cs2:
                DrawCs2Background(g, bounds, path);
                break;
            case ThemeCatalog.Pubg:
                DrawPubgBackground(g, bounds, path);
                break;
            case ThemeCatalog.Dota2:
                DrawDotaBackground(g, bounds, path);
                break;
            case ThemeCatalog.Metin2:
                DrawMetinBackground(g, bounds, path);
                break;
            case ThemeCatalog.Fortnite:
                DrawFortniteBackground(g, bounds, path);
                break;
            case ThemeCatalog.ClassicMsn:
            default:
                DrawClassicBackground(g, bounds, path);
                break;
        }
    }

    private void DrawThemeBorder(Graphics g, Rectangle card, int radius)
    {
        using GraphicsPath path = RoundedRect(card, radius);

        if (XS is { } xs) { DrawExtraBorder(g, card, path, xs); return; }
        switch (_config.Theme)
        {
            case ThemeCatalog.ClassicMsn:
            {
                using (var pen = new Pen(Color.FromArgb(240, 2, 20, 46), ScaleF(1.4f)))
                    g.DrawPath(pen, path);
                using (var pen = new Pen(Color.FromArgb(80, 180, 225, 255), 1f))
                using (var ip = RoundedRect(Rectangle.Inflate(card, -1, -1), Math.Max(1, radius - 1)))
                    g.DrawPath(pen, ip);
                break;
            }
            case ThemeCatalog.WindowsXp:
            {
                using (var pen = new Pen(Color.FromArgb(255, 0, 58, 116), ScaleF(1.4f)))
                    g.DrawPath(pen, path);
                using (var pen = new Pen(Color.FromArgb(110, 255, 255, 255), 1f))
                using (var ip = RoundedRect(Rectangle.Inflate(card, -1, -1), Math.Max(1, radius - 1)))
                    g.DrawPath(pen, ip);
                break;
            }
            case ThemeCatalog.WindowsVista:
            case ThemeCatalog.Windows7:
            case ThemeCatalog.GlassAero:
            {
                using (var pen = new Pen(Color.FromArgb(130, 0, 10, 22), 1f))
                using (var op = RoundedRect(Rectangle.Inflate(card, 1, 1), radius + 1))
                    g.DrawPath(pen, op);
                Color edge = _config.Theme == ThemeCatalog.GlassAero
                    ? Color.FromArgb(215, 236, 244, 255)
                    : Color.FromArgb(205, 226, 246, 255);
                using (var pen = new Pen(edge, ScaleF(1.25f)))
                    g.DrawPath(pen, path);
                using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                using (var ip = RoundedRect(Rectangle.Inflate(card, -1, -1), Math.Max(1, radius - 1)))
                    g.DrawPath(pen, ip);
                break;
            }
            case ThemeCatalog.Windows8:
            {
                using (var pen = new Pen(Color.FromArgb(255, 56, 56, 56), 1f))
                    g.DrawPath(pen, path);
                break;
            }
            case ThemeCatalog.Windows95: DrawWin95Border(g, card); break;
            case ThemeCatalog.Windows11: DrawSimpleBorder(g, path, Color.FromArgb(255, 224, 224, 224)); break;
            case ThemeCatalog.Dark: DrawSimpleBorder(g, path, Color.FromArgb(255, 60, 64, 67)); break;
            case ThemeCatalog.Terminal: DrawTerminalBorder(g, card); break;
            case ThemeCatalog.Neon: DrawNeonBorder(g, card, radius); break;
            case ThemeCatalog.StickyNote: DrawStickyBorder(g, card, path); break;
            case ThemeCatalog.Pixel: DrawPixelBorder(g, card); break;
            case ThemeCatalog.Sunset: DrawSimpleBorder(g, path, Color.FromArgb(140, 255, 255, 255)); break;
            case ThemeCatalog.Minecraft: DrawMinecraftBorder(g, card); break;
            case ThemeCatalog.Cs2: DrawCs2Border(g, card); break;
            case ThemeCatalog.Pubg: DrawPubgBorder(g, card); break;
            case ThemeCatalog.Dota2: DrawDotaBorder(g, card); break;
            case ThemeCatalog.Metin2: DrawMetinBorder(g, card); break;
            case ThemeCatalog.Fortnite: DrawFortniteBorder(g, card); break;
            case ThemeCatalog.Windows10:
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
            (0f, Color.FromArgb(a, 24, 62, 100)),
            (0.50f, Color.FromArgb(Math.Min(255, a + 18), 10, 36, 70)),
            (1f, Color.FromArgb(Math.Min(255, a + 30), 3, 14, 36))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Vista'ya özgü: sol üstten köşegen cam yansıması (belirgin kenarlı)
        using (var glare = new GraphicsPath())
        {
            glare.AddPolygon(new[]
            {
                new Point(card.X, card.Y),
                new Point(card.X + (int)(card.Width * 0.58f), card.Y),
                new Point(card.X, card.Y + (int)(card.Height * 0.95f)),
            });
            using var gb = Grad(card, 35f,
                (0f, Color.FromArgb(70, 190, 230, 255)),
                (1f, Color.FromArgb(12, 120, 190, 240)));
            g.FillPath(gb, glare);
        }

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
            (0f, Color.FromArgb(a, 118, 188, 240)),
            (0.45f, Color.FromArgb(Math.Min(255, a + 10), 66, 146, 214)),
            (1f, Color.FromArgb(Math.Min(255, a + 24), 34, 104, 178))))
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
        var pal = GetRawPalette();
        // Kullanıcı/global renkleri temanın zeminine uymuyorsa (ör. açık zeminde beyaz yazı)
        // okunmaz metin yerine temanın okunabilir varsayılanı kullanılır.
        Color surface = ApproxSurface();
        Color titleSurface = ApproxTitleSurface() ?? surface;
        bool lightSurface = Luminance(surface) > 0.5;
        bool lightTitle = Luminance(titleSurface) > 0.5;
        Color fallbackMain = lightSurface ? Color.FromArgb(28, 32, 38) : Color.White;
        Color fallbackSoft = lightSurface ? Color.FromArgb(92, 100, 112) : Color.FromArgb(226, 238, 252);
        Color fallbackTitle = lightTitle ? Color.FromArgb(28, 32, 38) : Color.White;
        return pal with
        {
            Title = Readable(pal.Title, titleSurface, fallbackTitle),
            Name = Readable(pal.Name, surface, fallbackMain),
            Message = Readable(pal.Message, surface, fallbackSoft),
        };
    }

    /// <summary>Başlığın çizildiği alan gövdeden farklı renkteyse (şerit/başlık çubuğu) o rengi verir.</summary>
    private Color? ApproxTitleSurface() => _config.Theme switch
    {
        ThemeCatalog.WindowsXp => Color.FromArgb(38, 122, 230),
        // Şerit Primary'den maviye geçer; metin sol tarafta, Primary'ye yakın.
        ThemeCatalog.Windows95 => Mix(Primary, Color.FromArgb(16, 132, 208), 0.25f),
        ThemeCatalog.Pixel => Primary,
        // Başlık beyaz iç panelin üstünde, dış yüzeyde durur.
        ThemeCatalog.Windows11 => ColSecondary(Color.FromArgb(243, 243, 243)),
        _ when XS is { TitleBar: not XTitleBar.None } => Primary,
        _ => null,
    };

    /// <summary>Temanın metin altındaki ortalama zemin rengi (kontrast denetimi için yaklaşık).</summary>
    private Color ApproxSurface() => _config.Theme switch
    {
        ThemeCatalog.WindowsXp => Color.FromArgb(242, 247, 253),
        ThemeCatalog.Windows10 => Color.FromArgb(249, 250, 252),
        ThemeCatalog.Windows8 => Color.FromArgb(33, 33, 33),
        ThemeCatalog.WindowsVista => Color.FromArgb(16, 56, 104),
        ThemeCatalog.Windows7 => Color.FromArgb(30, 92, 160),
        ThemeCatalog.GlassAero => Color.FromArgb(34, 48, 66),
        ThemeCatalog.Windows95 => ColSecondary(Color.FromArgb(192, 192, 192)),
        ThemeCatalog.Windows11 => Color.FromArgb(255, 255, 255), // iç panel ColorSecondary'den bağımsız, hep beyaz
        ThemeCatalog.Dark => ColSecondary(Color.FromArgb(35, 36, 39)),
        ThemeCatalog.Terminal => ColSecondary(Color.FromArgb(5, 10, 5)),
        ThemeCatalog.Neon => ColSecondary(Color.FromArgb(22, 12, 46)),
        ThemeCatalog.StickyNote => ColSecondary(Color.FromArgb(255, 243, 168)),
        ThemeCatalog.Pixel => ColSecondary(Color.FromArgb(26, 26, 46)),
        ThemeCatalog.Sunset => Mix(Primary, ColSecondary(Color.FromArgb(123, 47, 247)), 0.5f),
        ThemeCatalog.Minecraft => ColSecondary(Color.FromArgb(110, 76, 46)),
        ThemeCatalog.Cs2 => ColSecondary(Color.FromArgb(27, 32, 38)),
        ThemeCatalog.Pubg => ColSecondary(Color.FromArgb(58, 67, 42)),
        ThemeCatalog.Dota2 => ColSecondary(Color.FromArgb(24, 24, 27)),
        ThemeCatalog.Metin2 => ColSecondary(Color.FromArgb(50, 32, 18)),
        ThemeCatalog.Fortnite => ColSecondary(Color.FromArgb(34, 22, 92)),
        _ when XS != null => ColSecondary(Color.Gray),
        _ => Mix(Primary, Secondary, 0.6f),
    };

    private static double Luminance(Color c)
    {
        static double Lin(int v)
        {
            double s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    private static Color Readable(Color text, Color surface, Color fallback)
    {
        double l1 = Luminance(text), l2 = Luminance(surface);
        double ratio = (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05);
        return ratio >= 2.5 ? text : fallback;
    }

    private TextPalette GetRawPalette()
    {
        Color text = ParseColor(_config.ColorText, Color.White);
        Color msg = ParseColor(_config.ColorMessage, Color.FromArgb(212, 232, 255));

        if (XS is { } xs) return ExtraPalette(xs);

        return _config.Theme switch
        {
            ThemeCatalog.WindowsXp => new TextPalette(
                Color.White, Color.FromArgb(16, 46, 96), Color.FromArgb(56, 74, 104),
                Color.White, Color.White, true),
            ThemeCatalog.WindowsVista => new TextPalette(
                ParseColor(_config.ColorText, Color.White), ParseColor(_config.ColorText, Color.White),
                ParseColor(_config.ColorMessage, Color.FromArgb(226, 242, 255)),
                Color.White, Color.White, true),
            ThemeCatalog.Windows7 => new TextPalette(
                ParseColor(_config.ColorText, Color.White), ParseColor(_config.ColorText, Color.White),
                ParseColor(_config.ColorMessage, Color.FromArgb(230, 244, 255)),
                Color.White, Color.White, true),
            ThemeCatalog.GlassAero => new TextPalette(
                ParseColor(_config.ColorText, Color.White), ParseColor(_config.ColorText, Color.White),
                ParseColor(_config.ColorMessage, Color.FromArgb(224, 234, 246)),
                Color.White, Color.White, true),
            ThemeCatalog.Windows8 => new TextPalette(
                Mix(Accent, Color.White, 0.35f), ParseColor(_config.ColorText, Color.White),
                ParseColor(_config.ColorMessage, Color.FromArgb(204, 204, 204)),
                Color.White, Color.White, false),
            ThemeCatalog.Windows95 => new TextPalette(
                ParseColor(_config.ColorText, Color.White), ParseColor(_config.ColorMessage, Color.Black),
                ParseColor(_config.ColorMessage, Color.Black),
                Color.Black, Color.Black, false),
            ThemeCatalog.Windows11 => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(95, 95, 95)),
                Color.White, Color.FromArgb(60, 60, 60), false),
            ThemeCatalog.Dark => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(168, 174, 181)),
                Color.White, Color.FromArgb(200, 204, 210), false),
            ThemeCatalog.Terminal => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(31, 191, 85)),
                text, text, false),
            ThemeCatalog.Neon => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(201, 184, 255)),
                Color.White, ParseColor(_config.ColorAccent, Color.Cyan), true),
            ThemeCatalog.StickyNote => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(74, 66, 32)),
                Color.FromArgb(58, 48, 0), Color.FromArgb(90, 74, 0), false),
            ThemeCatalog.Pixel => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(200, 214, 229)),
                Color.FromArgb(26, 26, 46), Color.White, false),
            ThemeCatalog.Sunset => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(255, 233, 243)),
                Color.White, Color.White, true),
            ThemeCatalog.Minecraft => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(240, 230, 200)),
                Color.White, Color.White, true),
            ThemeCatalog.Cs2 => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(174, 182, 191)),
                Color.White, Color.FromArgb(190, 198, 206), false),
            ThemeCatalog.Pubg => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(207, 203, 168)),
                Color.FromArgb(28, 33, 20), Color.FromArgb(244, 241, 224), false),
            ThemeCatalog.Dota2 => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(184, 176, 160)),
                Color.FromArgb(234, 217, 168), ParseColor(_config.ColorAccent, Color.FromArgb(200, 162, 74)), false),
            ThemeCatalog.Metin2 => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(217, 201, 160)),
                Color.FromArgb(243, 226, 184), Color.FromArgb(243, 226, 184), true),
            ThemeCatalog.Fortnite => new TextPalette(
                text, text, ParseColor(_config.ColorMessage, Color.FromArgb(220, 230, 255)),
                Color.FromArgb(14, 12, 52), Color.White, true),
            ThemeCatalog.Windows10 => new TextPalette(
                ParseColor(_config.ColorText, Color.FromArgb(28, 32, 38)),
                ParseColor(_config.ColorText, Color.FromArgb(28, 32, 38)),
                ParseColor(_config.ColorMessage, Color.FromArgb(92, 100, 112)),
                Color.White, Color.White, false),
            _ => new TextPalette(
                text, text, msg, text, Color.White, true),
        };
    }
}
