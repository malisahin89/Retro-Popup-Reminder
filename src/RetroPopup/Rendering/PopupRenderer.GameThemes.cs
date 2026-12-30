using System.Drawing;
using System.Drawing.Drawing2D;
using RetroPopup.Models;

namespace RetroPopup.Rendering;

/// <summary>
/// Oyun arayüzlerinden esinlenen temalar: Minecraft, CS2, PUBG, Dota 2 ve Metin2.
/// Yalnızca renk, çerçeve ve düğme dili taklit edilir; logo, marka görseli veya telifli
/// yazı tipi kullanılmaz. Tüm çizimler kodla üretilir.
/// </summary>
public sealed partial class PopupRenderer
{
    private static Color Tint(Color c, float amount) =>
        amount >= 0 ? Mix(c, Color.White, amount) : Mix(c, Color.Black, -amount);

    // ===== MINECRAFT =====

    private void DrawMinecraftBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color dirt = ColSecondary(Color.FromArgb(122, 82, 48));
        using (var b = new SolidBrush(dirt)) g.FillPath(b, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);
        int px = Math.Max(3, Scale(4));

        // Toprak dokusu: sabit tohumlu piksel gürültüsü
        var rnd = new Random(1337);
        for (int y = card.Y; y < card.Bottom; y += px)
            for (int x = card.X; x < card.Right; x += px)
            {
                double v = rnd.NextDouble();
                if (v < 0.22) { using var b = new SolidBrush(Color.FromArgb(46, 0, 0, 0)); g.FillRectangle(b, x, y, px, px); }
                else if (v < 0.36) { using var b = new SolidBrush(Color.FromArgb(34, 255, 255, 255)); g.FillRectangle(b, x, y, px, px); }
            }

        // Üstte çim şeridi ve sarkan çim parçaları
        Color grass = Primary;
        int strip = px * 3;
        using (var b = new SolidBrush(grass)) g.FillRectangle(b, card.X, card.Y, card.Width, strip);
        for (int x = card.X; x < card.Right; x += px)
        {
            double v = rnd.NextDouble();
            int extra = v < 0.30 ? 2 : (v < 0.62 ? 1 : 0);
            if (extra > 0)
                using (var b = new SolidBrush(grass)) g.FillRectangle(b, x, card.Y + strip, px, extra * px);
            if (v > 0.8)
                using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillRectangle(b, x, card.Y, px, px);
            else if (v < 0.15)
                using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillRectangle(b, x, card.Y + px, px, px);
        }
        g.Restore(state);
    }

    private void DrawMinecraftBorder(Graphics g, Rectangle card)
    {
        int px = Math.Max(2, Scale(3));
        Color dark = ParseColor(_config.ColorBorder, Color.FromArgb(31, 31, 31));
        using (var b = new SolidBrush(dark))
        {
            g.FillRectangle(b, card.X, card.Y, card.Width, px);
            g.FillRectangle(b, card.X, card.Bottom - px, card.Width, px);
            g.FillRectangle(b, card.X, card.Y, px, card.Height);
            g.FillRectangle(b, card.Right - px, card.Y, px, card.Height);
        }
        using (var hi = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
        {
            g.FillRectangle(hi, card.X + px, card.Y + px, card.Width - px * 2, 1);
            g.FillRectangle(hi, card.X + px, card.Y + px, 1, card.Height - px * 2);
        }
        using (var lo = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
        {
            g.FillRectangle(lo, card.X + px, card.Bottom - px - 1, card.Width - px * 2, 1);
            g.FillRectangle(lo, card.Right - px - 1, card.Y + px, 1, card.Height - px * 2);
        }
    }

    /// <summary>Minecraft düğmesi: taş gri, kalın siyah çerçeve, köşe vurguları. Üzerine gelince mavi-mor ton.</summary>
    private void DrawMinecraftButton(Graphics g, Rectangle b, bool hover, Color? accent)
    {
        Color stone = accent ?? Accent;
        Color fill = hover ? Mix(stone, Color.FromArgb(124, 133, 190), 0.65f) : stone;
        int px = Math.Max(2, Scale(2));
        var oldMode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        using (var bg = new SolidBrush(Color.FromArgb(18, 18, 18))) g.FillRectangle(bg, b);
        var inner = Rectangle.Inflate(b, -px, -px);
        using (var fb = new SolidBrush(fill)) g.FillRectangle(fb, inner);
        using (var hi = new SolidBrush(Tint(fill, 0.45f)))
        {
            g.FillRectangle(hi, inner.X, inner.Y, inner.Width, px);
            g.FillRectangle(hi, inner.X, inner.Y, px, inner.Height);
        }
        using (var lo = new SolidBrush(Tint(fill, -0.45f)))
        {
            g.FillRectangle(lo, inner.X, inner.Bottom - px, inner.Width, px);
            g.FillRectangle(lo, inner.Right - px, inner.Y, px, inner.Height);
        }
        g.SmoothingMode = oldMode;
    }

    // ===== COUNTER-STRIKE 2 =====

    private void DrawCs2Background(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color baseColor = ColSecondary(Color.FromArgb(27, 32, 38));
        using (var lg = Grad(card, 90f, (0f, Lighten(baseColor, 12)), (1f, Mix(baseColor, Color.Black, 0.35f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Üstte iki takımın rengi: solda mavi, sağda turuncu
        Color blue = Color.FromArgb(93, 121, 174);
        int bar = Math.Max(3, Scale(5));
        using (var left = new SolidBrush(blue)) g.FillRectangle(left, card.X, card.Y, card.Width / 2, bar);
        using (var right = new SolidBrush(Primary))
            g.FillRectangle(right, card.X + card.Width / 2, card.Y, card.Width - card.Width / 2, bar);

        // Çapraz ince tarama (taktik ekran dokusu)
        using (var pen = new Pen(Color.FromArgb(10, 255, 255, 255), 1f))
            for (int x = card.X - card.Height; x < card.Right; x += Math.Max(6, Scale(10)))
                g.DrawLine(pen, x, card.Bottom, x + card.Height, card.Y);

        // Başlık ayırıcı: kısa vurgu + ince çizgi
        int sepY = card.Y + Scale(52);
        using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
            g.DrawLine(pen, card.X + Scale(16), sepY, card.Right - Scale(16), sepY);
        using (var acc = new Pen(blue, Math.Max(2f, ScaleF(2f))))
            g.DrawLine(acc, card.X + Scale(16), sepY, card.X + Scale(56), sepY);
        using (var acc = new Pen(Primary, Math.Max(2f, ScaleF(2f))))
            g.DrawLine(acc, card.Right - Scale(56), sepY, card.Right - Scale(16), sepY);
        g.Restore(state);
    }

    private void DrawCs2Border(Graphics g, Rectangle card)
    {
        using (var pen = new Pen(Color.FromArgb(90, Primary), 1f))
            g.DrawRectangle(pen, card.X, card.Y, card.Width - 1, card.Height - 1);

        // Köşe işaretleri (nişangâh/HUD köşeleri)
        int len = Math.Max(8, Scale(16));
        using var corner = new Pen(Primary, Math.Max(2f, ScaleF(2f)));
        g.DrawLine(corner, card.X, card.Y + len, card.X, card.Y);
        g.DrawLine(corner, card.X, card.Y, card.X + len, card.Y);
        g.DrawLine(corner, card.Right - 1 - len, card.Bottom - 1, card.Right - 1, card.Bottom - 1);
        g.DrawLine(corner, card.Right - 1, card.Bottom - 1, card.Right - 1, card.Bottom - 1 - len);
    }

    // ===== PUBG =====

    private void DrawPubgBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color olive = ColSecondary(Color.FromArgb(58, 67, 42));
        using (var lg = Grad(card, 90f, (0f, Lighten(olive, 10)), (1f, Mix(olive, Color.Black, 0.30f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Kamuflaj lekeleri (sabit tohumlu)
        var rnd = new Random(2024);
        for (int i = 0; i < 16; i++)
        {
            int w = rnd.Next(card.Width / 8, card.Width / 3);
            int h = rnd.Next(card.Height / 8, card.Height / 3);
            int x = card.X + rnd.Next(-w / 3, card.Width);
            int y = card.Y + rnd.Next(-h / 3, card.Height);
            bool dark = i % 2 == 0;
            using var b = new SolidBrush(dark ? Color.FromArgb(46, 18, 24, 10) : Color.FromArgb(40, 120, 134, 84));
            g.FillEllipse(b, x, y, w, h);
        }

        // Üstte tehlike şeridi (sarı/siyah çapraz)
        int band = Math.Max(6, Scale(9));
        using (var black = new SolidBrush(Color.FromArgb(235, 22, 24, 16)))
            g.FillRectangle(black, card.X, card.Y, card.Width, band);
        using (var yellow = new SolidBrush(Primary))
        {
            int step = band * 2;
            for (int x = card.X - band; x < card.Right + band; x += step)
            {
                var pts = new[]
                {
                    new Point(x, card.Y + band), new Point(x + band, card.Y),
                    new Point(x + band + band / 2, card.Y), new Point(x + band / 2, card.Y + band),
                };
                g.FillPolygon(yellow, pts);
            }
        }

        // Alt kararma
        using (var lg = Grad(card, 90f, (0.6f, Color.FromArgb(0, 0, 0, 0)), (1f, Color.FromArgb(90, 0, 0, 0))))
            g.FillRectangle(lg, card);
        g.Restore(state);
    }

    private void DrawPubgBorder(Graphics g, Rectangle card)
    {
        using (var pen = new Pen(Color.FromArgb(255, ParseColor(_config.ColorBorder, Color.FromArgb(28, 33, 20))), Math.Max(2f, ScaleF(2.4f))))
            g.DrawRectangle(pen, card.X + 1, card.Y + 1, card.Width - 3, card.Height - 3);
        using (var inner = new Pen(Color.FromArgb(120, Primary), 1f))
            g.DrawRectangle(inner, card.X + Scale(4), card.Y + Scale(4), card.Width - Scale(8) - 1, card.Height - Scale(8) - 1);
    }

    // ===== DOTA 2 =====

    private void DrawDotaBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color baseColor = ColSecondary(Color.FromArgb(23, 23, 26));
        using (var lg = Grad(card, 90f, (0f, Lighten(baseColor, 14)), (1f, Mix(baseColor, Color.Black, 0.4f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Alttan yükselen kızıl parıltı
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(card.X - card.Width * 0.1f, card.Bottom - card.Height * 0.55f, card.Width * 1.2f, card.Height * 1.1f);
            using var pg = new PathGradientBrush(p)
            {
                CenterColor = Color.FromArgb(110, Primary),
                SurroundColors = new[] { Color.FromArgb(0, Primary) },
            };
            g.FillPath(pg, p);
        }

        // Altın başlık ayırıcısı: uçlarda solan çizgi ve ortada elmas
        int sepY = card.Y + Scale(52);
        using (var lg = Grad(new Rectangle(card.X + Scale(14), sepY - 1, card.Width - Scale(28), 3), 0f,
            (0f, Color.FromArgb(0, Accent)), (0.5f, Color.FromArgb(220, Accent)), (1f, Color.FromArgb(0, Accent))))
            g.FillRectangle(lg, card.X + Scale(14), sepY, card.Width - Scale(28), Math.Max(1, Scale(1)));
        DrawDiamond(g, card.X + card.Width / 2, sepY, Math.Max(3, Scale(4)), Accent);
        g.Restore(state);
    }

    private void DrawDiamond(Graphics g, int cx, int cy, int r, Color color)
    {
        var pts = new[] { new Point(cx, cy - r), new Point(cx + r, cy), new Point(cx, cy + r), new Point(cx - r, cy) };
        using var b = new SolidBrush(color);
        g.FillPolygon(b, pts);
        using var pen = new Pen(Color.FromArgb(160, 0, 0, 0), 1f);
        g.DrawPolygon(pen, pts);
    }

    private void DrawDotaBorder(Graphics g, Rectangle card)
    {
        Color gold = ParseColor(_config.ColorBorder, Color.FromArgb(200, 162, 74));
        using (var path = RoundedRect(card, Math.Max(1, Scale(3))))
        using (var outer = new Pen(gold, 1.6f))
            g.DrawPath(outer, path);
        var inset = Rectangle.Inflate(card, -Scale(4), -Scale(4));
        using (var path = RoundedRect(inset, Math.Max(1, Scale(2))))
        using (var inner = new Pen(Color.FromArgb(90, gold), 1f))
            g.DrawPath(inner, path);
        int d = Math.Max(3, Scale(5));
        DrawDiamond(g, card.X + 1, card.Y + 1, d, gold);
        DrawDiamond(g, card.Right - 1, card.Y + 1, d, gold);
        DrawDiamond(g, card.X + 1, card.Bottom - 1, d, gold);
        DrawDiamond(g, card.Right - 1, card.Bottom - 1, d, gold);
    }

    // ===== METIN2 =====

    private void DrawMetinBackground(Graphics g, Rectangle card, GraphicsPath path)
    {
        Color wood = ColSecondary(Color.FromArgb(58, 38, 22));
        using (var lg = Grad(card, 90f, (0f, Lighten(wood, 14)), (1f, Mix(wood, Color.Black, 0.35f))))
            g.FillPath(lg, path);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        // Deri dokusu: sabit tohumlu koyu ve açık benekler
        var rnd = new Random(99);
        for (int i = 0; i < 1100; i++)
        {
            Color speck = i % 3 == 0 ? Color.FromArgb(22, 255, 220, 170) : Color.FromArgb(48, 0, 0, 0);
            using var b = new SolidBrush(speck);
            g.FillEllipse(b, card.X + rnd.Next(card.Width), card.Y + rnd.Next(card.Height), Scale(3), Scale(2));
        }

        // Bronz başlık bandı ve altın alt çizgisi
        var header = new Rectangle(card.X, card.Y, card.Width, Scale(50));
        using (var hb = Grad(header, 90f,
            (0f, Color.FromArgb(150, 130, 96, 48)), (0.5f, Color.FromArgb(110, 70, 48, 22)), (1f, Color.FromArgb(150, 20, 12, 4))))
            g.FillRectangle(hb, header);
        using (var gold = new Pen(Primary, Math.Max(1.5f, ScaleF(1.6f))))
            g.DrawLine(gold, header.X, header.Bottom, header.Right, header.Bottom);
        using (var dark = new Pen(Color.FromArgb(160, 0, 0, 0), 1f))
            g.DrawLine(dark, header.X, header.Bottom + 2, header.Right, header.Bottom + 2);

        // Alt kenarda sıcak ışık
        using (var lg = Grad(card, 90f, (0.7f, Color.FromArgb(0, 255, 180, 80)), (1f, Color.FromArgb(34, 255, 180, 80))))
            g.FillRectangle(lg, card);
        g.Restore(state);
    }

    private void DrawMetinBorder(Graphics g, Rectangle card)
    {
        int radius = CardRadius;
        Color gold = ParseColor(_config.ColorBorder, Color.FromArgb(184, 137, 59));
        using (var path = RoundedRect(card, radius))
        using (var dark = new Pen(Color.FromArgb(240, 26, 15, 7), 2.4f))
            g.DrawPath(dark, path);
        var mid = Rectangle.Inflate(card, -Scale(3), -Scale(3));
        using (var path = RoundedRect(mid, Math.Max(1, radius - 2)))
        using (var goldPen = new Pen(gold, Math.Max(1.5f, ScaleF(1.8f))))
            g.DrawPath(goldPen, path);
        var inner = Rectangle.Inflate(card, -Scale(6), -Scale(6));
        using (var path = RoundedRect(inner, Math.Max(1, radius - 4)))
        using (var inPen = new Pen(Color.FromArgb(150, 20, 10, 4), 1f))
            g.DrawPath(inPen, path);

        // Metal köşe plakaları ve perçinleri
        int len = Scale(20), thick = Scale(7), r = Math.Max(2, Scale(2));
        foreach (var (x, y, dx, dy) in new[]
        {
            (card.X, card.Y, 1, 1), (card.Right - 1, card.Y, -1, 1),
            (card.X, card.Bottom - 1, 1, -1), (card.Right - 1, card.Bottom - 1, -1, -1),
        })
        {
            var plate = new[]
            {
                new Point(x, y), new Point(x + dx * len, y), new Point(x + dx * len, y + dy * thick),
                new Point(x + dx * thick, y + dy * thick), new Point(x + dx * thick, y + dy * len), new Point(x, y + dy * len),
            };
            using (var metal = new SolidBrush(gold)) g.FillPolygon(metal, plate);
            using (var edge = new Pen(Color.FromArgb(220, 40, 24, 8), 1f)) g.DrawPolygon(edge, plate);
            using var rivet = new SolidBrush(Lighten(gold, 60));
            g.FillEllipse(rivet, x + dx * thick / 2 + dx - r, y + dy * thick / 2 + dy - r, r * 2, r * 2);
        }
    }

    // ===== KAPATMA DÜĞMESİ =====

    private bool DrawGameCloseButton(Graphics g, Rectangle r, bool hover, TextPalette pal)
    {
        switch (_config.Theme)
        {
            case ThemeCatalog.Minecraft:
            {
                var box = Rectangle.Inflate(r, -Scale(2), -Scale(2));
                DrawMinecraftButton(g, box, hover, null);
                DrawCross(g, box, Color.White, 2.0f, 0.28f);
                return true;
            }
            case ThemeCatalog.Cs2:
            {
                if (hover) FillRoundedOwned(g, Brush(Color.FromArgb(60, Primary)), r, 1);
                DrawCross(g, r, hover ? Primary : Color.FromArgb(190, 198, 206), 1.7f, 0.32f);
                return true;
            }
            case ThemeCatalog.Pubg:
            {
                if (hover) FillRoundedOwned(g, Brush(Primary), r, 0);
                DrawCross(g, r, hover ? Color.FromArgb(28, 33, 20) : Color.FromArgb(244, 241, 224), 2.0f, 0.30f);
                return true;
            }
            case ThemeCatalog.Dota2:
            {
                using var pen = new Pen(Color.FromArgb(hover ? 255 : 150, Accent), 1f);
                g.DrawEllipse(pen, Rectangle.Inflate(r, -Scale(2), -Scale(2)));
                DrawCross(g, r, hover ? Lighten(Accent, 40) : Accent, 1.5f, 0.34f);
                return true;
            }
            case ThemeCatalog.Metin2:
            {
                var box = Rectangle.Inflate(r, -Scale(1), -Scale(1));
                using (var lg = Grad(box, 90f, (0f, hover ? Color.FromArgb(190, 70, 50) : Color.FromArgb(150, 52, 36)),
                    (1f, hover ? Color.FromArgb(110, 30, 18) : Color.FromArgb(80, 22, 12))))
                    FillRoundedBrush(g, lg, box, Math.Max(2, Scale(3)));
                using (var pen = new Pen(Primary, 1.3f)) DrawRounded(g, pen, box, Math.Max(2, Scale(3)));
                DrawCross(g, box, Color.FromArgb(243, 226, 184), 1.6f, 0.30f);
                return true;
            }
            case ThemeCatalog.Fortnite:
            {
                var box = Rectangle.Inflate(r, -Scale(2), -Scale(2));
                DrawFortniteButton(g, box, hover, null);
                DrawCross(g, box, Color.FromArgb(14, 12, 52), 2.0f, 0.30f);
                return true;
            }
        }
        return DrawExtraClose(g, r, hover, pal);
    }

    // ===== EYLEM DÜĞMESİ =====

    private bool DrawGameActionButton(Graphics g, Rectangle b, bool hover, TextPalette pal, string text,
        Color? effectiveAccent, string? icon)
    {
        switch (_config.Theme)
        {
            case ThemeCatalog.Minecraft:
            {
                DrawMinecraftButton(g, b, hover, effectiveAccent);
                DrawButtonText(g, b, pal, true, text, icon);
                return true;
            }
            case ThemeCatalog.Cs2:
            {
                Color orange = effectiveAccent ?? Primary;
                using (var br = new SolidBrush(hover ? orange : Color.FromArgb(255, 42, 49, 56)))
                    g.FillRectangle(br, b);
                using (var pen = new Pen(Color.FromArgb(hover ? 255 : 150, orange), 1f))
                    g.DrawRectangle(pen, b.X, b.Y, b.Width - 1, b.Height - 1);
                using (var bar = new SolidBrush(orange))
                    g.FillRectangle(bar, b.X, b.Y, Math.Max(2, Scale(3)), b.Height);
                DrawButtonText(g, b, hover ? pal with { Button = Color.FromArgb(20, 24, 28) } : pal, false, text, icon);
                return true;
            }
            case ThemeCatalog.Pubg:
            {
                Color yellow = effectiveAccent ?? Primary;
                Color fill = hover ? Lighten(yellow, 26) : yellow;
                using (var br = new SolidBrush(fill)) g.FillRectangle(br, b);
                using (var edge = new SolidBrush(Tint(fill, -0.35f)))
                    g.FillRectangle(edge, b.X, b.Bottom - Math.Max(2, Scale(3)), b.Width, Math.Max(2, Scale(3)));
                using (var pen = new Pen(Color.FromArgb(200, 28, 33, 20), 1f))
                    g.DrawRectangle(pen, b.X, b.Y, b.Width - 1, b.Height - 1);
                DrawButtonText(g, b, pal, false, text, icon);
                return true;
            }
            case ThemeCatalog.Dota2:
            {
                int rad = Math.Max(2, Scale(3));
                Color red = effectiveAccent is Color ea ? Mix(ea, Color.Black, 0.3f) : Primary;
                using (var lg = Grad(b, 90f,
                    (0f, hover ? Lighten(red, 34) : Lighten(red, 8)),
                    (1f, hover ? Mix(red, Color.Black, 0.3f) : Mix(red, Color.Black, 0.62f))))
                    FillRoundedBrush(g, lg, b, rad);
                using (var gold = new Pen(Accent, 1.3f)) DrawRounded(g, gold, b, rad);
                using (var glint = new Pen(Color.FromArgb(70, 255, 255, 255), 1f))
                    g.DrawLine(glint, b.X + rad, b.Y + 2, b.Right - rad, b.Y + 2);
                DrawButtonText(g, b, pal, true, text, icon);
                return true;
            }
            case ThemeCatalog.Metin2:
            {
                int rad = Math.Max(2, Scale(4));
                Color red = effectiveAccent ?? Accent;
                using (var lg = Grad(b, 90f,
                    (0f, hover ? Lighten(red, 52) : Lighten(red, 26)),
                    (0.5f, hover ? Lighten(red, 14) : red),
                    (1f, Mix(red, Color.Black, hover ? 0.35f : 0.55f))))
                    FillRoundedBrush(g, lg, b, rad);
                using (var dark = new Pen(Color.FromArgb(220, 30, 16, 6), 1.4f)) DrawRounded(g, dark, b, rad);
                using (var gold = new Pen(Primary, 1f)) DrawRounded(g, gold, Rectangle.Inflate(b, -1, -1), Math.Max(1, rad - 1));
                DrawButtonText(g, b, pal, true, text, icon);
                return true;
            }
            case ThemeCatalog.Fortnite:
            {
                DrawFortniteButton(g, b, hover, effectiveAccent);
                DrawButtonText(g, b, pal, false, text, icon);
                return true;
            }
        }
        return DrawExtraAction(g, b, hover, pal, text, effectiveAccent, icon);
    }
}
