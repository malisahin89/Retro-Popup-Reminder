using RetroPopup.Properties;
using System.Drawing;
using RetroPopup.Models;
using System.Drawing.Drawing2D;

namespace RetroPopup.Rendering;

public sealed partial class PopupRenderer
{
    private void DrawContent(Graphics g, Rectangle card)
    {
        TextPalette pal = GetPalette();
        Rectangle close = CloseRect;

        // --- İkon ---
        if (Chrome != XChrome.Default)
        {
            // Bu pencerelerin başlığında ikon bulunmaz.
        }
        else if (Decor == XDecor.Visor)
        {
            DrawVisor(g, new Rectangle(card.X + Scale(16), card.Y + Scale(13), Scale(38), Scale(26)));
        }
        else if (_config.Theme == ThemeCatalog.Windows8)
        {
            Rectangle tile = new(card.X + Scale(14), card.Y + Scale(9), Scale(38), Scale(38));
            using GraphicsPath tp = RoundedRect(tile, Scale(2));
            using (var tb = new SolidBrush(Primary))
                g.FillPath(tb, tp);
            var env = new Rectangle(tile.X + Scale(9), tile.Y + Scale(11), Scale(20), Scale(15));
            DrawEnvelope(g, env, Color.White, Color.FromArgb(228, 238, 248), Color.FromArgb(110, 0, 50, 100));
        }
        else
        {
            Rectangle icon = new(card.X + Scale(16), card.Y + Scale(11), Scale(38), Scale(30));
            if (_config.Theme == ThemeCatalog.ClassicMsn)
            {
                DrawButterfly(g, icon);
            }
            else
            {
                (Color top, Color bottom, Color line) = _config.Theme switch
                {
                    ThemeCatalog.WindowsXp => (Color.FromArgb(255, 248, 224), Color.FromArgb(255, 178, 64), Color.FromArgb(140, 82, 0)),
                    ThemeCatalog.Windows10 => (Color.FromArgb(86, 168, 244), Color.FromArgb(12, 96, 196), Color.FromArgb(200, 255, 255, 255)),
                    ThemeCatalog.WindowsVista => (Color.FromArgb(255, 255, 255), Color.FromArgb(190, 222, 248), Color.FromArgb(88, 132, 176)),
                    ThemeCatalog.Windows7 => (Color.FromArgb(255, 255, 255), Color.FromArgb(196, 226, 250), Color.FromArgb(80, 126, 172)),
                    ThemeCatalog.GlassAero => (Color.FromArgb(255, 255, 255), Color.FromArgb(206, 222, 240), Color.FromArgb(96, 116, 140)),
                    ThemeCatalog.Windows95 => (Color.FromArgb(255, 255, 224), Color.FromArgb(230, 200, 90), Color.FromArgb(10, 10, 10)),
                    ThemeCatalog.Windows11 => (Color.FromArgb(120, 190, 250), Color.FromArgb(0, 103, 192), Color.FromArgb(255, 255, 255)),
                    ThemeCatalog.Dark => (Color.FromArgb(110, 170, 255), Color.FromArgb(36, 100, 210), Color.FromArgb(230, 236, 255)),
                    ThemeCatalog.Terminal => (Color.FromArgb(0, 60, 20), Color.FromArgb(0, 110, 40), Color.FromArgb(51, 255, 119)),
                    ThemeCatalog.Neon => (Color.FromArgb(120, 40, 160), Color.FromArgb(40, 10, 90), Color.FromArgb(0, 240, 255)),
                    ThemeCatalog.StickyNote => (Color.FromArgb(255, 252, 230), Color.FromArgb(240, 214, 120), Color.FromArgb(130, 100, 0)),
                    ThemeCatalog.Pixel => (Color.FromArgb(249, 199, 79), Color.FromArgb(233, 69, 96), Color.FromArgb(255, 255, 255)),
                    ThemeCatalog.Sunset => (Color.FromArgb(255, 240, 200), Color.FromArgb(255, 150, 110), Color.FromArgb(255, 255, 255)),
                    ThemeCatalog.Minecraft => (Color.FromArgb(230, 230, 230), Color.FromArgb(150, 150, 150), Color.FromArgb(40, 40, 40)),
                    ThemeCatalog.Cs2 => (Color.FromArgb(70, 77, 86), Color.FromArgb(36, 42, 49), Color.FromArgb(240, 161, 59)),
                    ThemeCatalog.Pubg => (Color.FromArgb(204, 200, 164), Color.FromArgb(150, 146, 110), Color.FromArgb(40, 48, 28)),
                    ThemeCatalog.Dota2 => (Color.FromArgb(96, 34, 34), Color.FromArgb(42, 14, 14), Color.FromArgb(200, 162, 74)),
                    ThemeCatalog.Metin2 => (Color.FromArgb(236, 206, 146), Color.FromArgb(176, 124, 62), Color.FromArgb(60, 36, 16)),
                    ThemeCatalog.Fortnite => (Color.FromArgb(255, 236, 90), Color.FromArgb(255, 184, 0), Color.FromArgb(20, 16, 70)),
                    _ => ExtraEnvelope(),
                };
                DrawEnvelope(g, icon, top, bottom, line);
            }
        }

        // --- Başlık ---
        string titleFamily = ThemeFontFamily() ?? (_config.Theme is ThemeCatalog.WindowsXp or ThemeCatalog.ClassicMsn
            ? PickFont("Tahoma", "Segoe UI")
            : PickFont("Segoe UI Semibold", "Segoe UI"));
        RectangleF titleRect = TitleRect(card);
        // Çizgili başlıklarda yazı küçük durur; yoksa sürükleme çizgileri kapanır.
        float titleScale = Chrome is XChrome.ClassicMac or XChrome.Amiga || Decor == XDecor.Winamp ? 0.8f : 1f;
        float titleSize = FitLineSize(g, _config.Title, titleFamily, ScaleFont(_config.FontSizeTitle * titleScale), titleRect.Width);
        using (Font titleFont = new(titleFamily, titleSize, FontStyle.Bold))
        using (StringFormat sf = SingleLine())
        {
            if (Chrome != XChrome.Default) sf.Alignment = StringAlignment.Center;
            DrawTitleStripes(g, card, titleRect, MeasureLine(g, _config.Title ?? string.Empty, titleFamily, titleSize), pal);
            DrawText(g, _config.Title, titleFont, pal.Title, titleRect, sf, pal.Shadow);
        }

        // --- Kapatma düğmesi ---
        DrawCloseButton(g, close, HoverClose, pal);

        // --- Yerleşim (küçük yüksekliklerde sıkıştırılmış düzen) ---
        Rectangle buttonRow = ActionRowBounds();
        int contentTop = card.Y + Scale(52) + Scale(8);
        int contentBottom = buttonRow.Y - Scale(10);
        int available = Math.Max(Scale(24), contentBottom - contentTop);
        bool compact = available < Scale(108);

        Rectangle avatar = compact
            ? new Rectangle(card.X + Scale(20), contentTop,
                Math.Clamp(available, Scale(24), Scale(96)), Math.Clamp(available, Scale(24), Scale(96)))
            : AvatarRect(card);

        int avatarRadius = _config.Theme switch
        {
            ThemeCatalog.WindowsXp => Scale(5),
            ThemeCatalog.Windows8 => Scale(2),
            ThemeCatalog.Windows10 => 0,
            ThemeCatalog.Windows95 or ThemeCatalog.Terminal or ThemeCatalog.Pixel
                or ThemeCatalog.Minecraft or ThemeCatalog.Cs2 or ThemeCatalog.Pubg => 0,
            ThemeCatalog.Dota2 or ThemeCatalog.Metin2 or ThemeCatalog.Fortnite => Scale(3),
            ThemeCatalog.StickyNote => Scale(2),
            _ when XS is { Sharp: true } => 0,
            _ => Scale(8)
        };
        DrawAvatarBlock(g, avatar, avatarRadius);

        // --- İsim ve mesaj ---
        string bodyFamily = ThemeFontFamily() ?? (_config.Theme is ThemeCatalog.WindowsXp or ThemeCatalog.ClassicMsn
            ? PickFont("Tahoma", "Segoe UI")
            : PickFont("Segoe UI", "Tahoma"));

        int textX = avatar.Right + Scale(18);
        int textW = Math.Max(Scale(50), card.Right - Scale(20) - textX);

        RectangleF nameRect;
        RectangleF msgRect;
        float nameSize;
        float msgSize;
        if (compact)
        {
            int nameH = Math.Clamp(available / 2, Scale(14), Scale(28));
            nameRect = new RectangleF(textX, contentTop - Scale(1), textW, nameH);
            int msgY = contentTop + nameH - Scale(2);
            msgRect = new RectangleF(textX, msgY, textW, Math.Max(Scale(10), contentBottom - msgY));
            nameSize = ScaleFont(Math.Min(_config.FontSizeName, 16f));
            msgSize = ScaleFont(Math.Min(_config.FontSizeMessage, 13f));
        }
        else
        {
            nameRect = new RectangleF(textX, card.Y + Scale(67), textW, Scale(30));
            int msgY = card.Y + Scale(99);
            msgRect = new RectangleF(textX, msgY, textW,
                Math.Max(Scale(18), card.Bottom - Scale(58) - msgY));
            nameSize = ScaleFont(_config.FontSizeName);
            msgSize = ScaleFont(_config.FontSizeMessage);
        }

        using (Font nameFont = new(bodyFamily, FitLineSize(g, _config.Name, bodyFamily, nameSize, nameRect.Width), FontStyle.Bold))
        using (StringFormat nameFmt = SingleLine())
        using (StringFormat msgFmt = Wrapped())
        using (Font msgFont = FitMessageFont(g, _config.Message, bodyFamily, msgSize, msgRect, msgFmt))
        {
            if (Decor == XDecor.Winamp) DrawLcdPanel(g, nameRect, msgRect);
            DrawText(g, _config.Name, nameFont, pal.Name, nameRect, nameFmt, pal.Shadow);
            DrawText(g, _config.Message, msgFont, pal.Message, msgRect, msgFmt, pal.Shadow);
        }
        // Actions and snooze buttons
        var layout = ComputeLayout();
        foreach (var hit in layout.Actions)
        {
            bool hover = HoverActionIndex == hit.ActionIndex;
            DrawActionButton(g, hit.Rect, hover, pal, hit.Action.Label,
                ParseColor(hit.Action.AccentColor, Color.Transparent), hit.Action.Icon);
        }

        if (layout.Overflow != null)
        {
            string moreLabel = Strings.Get("Action_OverflowMore", layout.Overflow.HiddenActionIndices.Count);
            DrawActionButton(g, layout.Overflow.Rect, HoverOverflow, pal, moreLabel, null, string.Empty);
        }

        foreach (var hit in layout.Snoozes)
        {
            bool hover = HoverSnoozeIndex == hit.SnoozeIndex;
            DrawActionButton(g, hit.Rect, hover, pal, hit.Snooze.Label, null, string.Empty);
        }
    }

    /// <summary>
    /// Mesaj verilen kutuya sığmıyorsa yazı tipini (en fazla 9 pt'ye kadar) küçültür;
    /// yine sığmazsa fazlası çizimde "..." ile kesilir.
    /// </summary>
    private Font FitMessageFont(Graphics g, string? text, string family, float size, RectangleF rect, StringFormat fmt)
    {
        float min = Math.Min(size, ScaleFont(9f));
        float current = size;
        while (current > min && !string.IsNullOrEmpty(text))
        {
            using var probe = new Font(family, current, FontStyle.Regular);
            var measured = g.MeasureString(text, probe, new SizeF(rect.Width, 100000f), StringFormat.GenericDefault);
            if (measured.Height <= rect.Height) break;
            current -= 0.5f;
        }
        return new Font(family, Math.Max(min, current), FontStyle.Regular);
    }

    // ===== İKONLAR =====

    private void DrawEnvelope(Graphics g, Rectangle r, Color top, Color bottom, Color line)
    {
        int rad = Math.Max(1, Scale(3));

        using (GraphicsPath shadow = RoundedRect(new Rectangle(r.X, r.Y + Scale(1), r.Width, r.Height), rad))
        using (var sb = new SolidBrush(Color.FromArgb(46, 0, 15, 40)))
            g.FillPath(sb, shadow);

        using GraphicsPath path = RoundedRect(r, rad);
        using (var lg = Grad(r, 90f, (0f, top), (1f, bottom)))
            g.FillPath(lg, path);

        using (var pen = new Pen(line, ScaleF(1.15f)))
        {
            g.DrawPath(pen, path);
            float midY = r.Y + r.Height * 0.52f;
            g.DrawLine(pen, r.X + 1, r.Y + 2, r.X + r.Width / 2f, midY);
            g.DrawLine(pen, r.Right - 1, r.Y + 2, r.X + r.Width / 2f, midY);
            g.DrawLine(pen, r.X + 1, r.Bottom - 1, r.X + r.Width * 0.34f, r.Y + r.Height * 0.42f);
            g.DrawLine(pen, r.Right - 1, r.Bottom - 1, r.X + r.Width * 0.66f, r.Y + r.Height * 0.42f);
        }

        // Üst parlaklık
        var gloss = new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, Math.Max(2, r.Height / 3));
        using GraphicsPath gp = RoundedRect(gloss, Math.Max(1, Scale(2)));
        using (var lg = Grad(gloss, 90f,
            (0f, Color.FromArgb(120, 255, 255, 255)),
            (1f, Color.FromArgb(0, 255, 255, 255))))
            g.FillPath(lg, gp);
    }

    private void DrawButterfly(Graphics g, RectangleF r)
    {
        float W = r.Width, H = r.Height;
        PointF P(float x, float y) => new(r.X + W * x, r.Y + H * y);

        using var wings = new GraphicsPath();

        // Sol üst kanat
        wings.StartFigure();
        wings.AddBezier(P(0.48f, 0.46f), P(0.38f, 0.25f), P(0.17f, 0.02f), P(0.07f, 0.11f));
        wings.AddBezier(P(0.07f, 0.11f), P(-0.01f, 0.23f), P(0.13f, 0.42f), P(0.47f, 0.53f));
        wings.CloseFigure();

        // Sağ üst kanat
        wings.StartFigure();
        wings.AddBezier(P(0.52f, 0.46f), P(0.62f, 0.25f), P(0.83f, 0.02f), P(0.93f, 0.11f));
        wings.AddBezier(P(0.93f, 0.11f), P(1.01f, 0.23f), P(0.87f, 0.42f), P(0.53f, 0.53f));
        wings.CloseFigure();

        // Sol alt kanat
        wings.StartFigure();
        wings.AddBezier(P(0.47f, 0.55f), P(0.30f, 0.58f), P(0.11f, 0.64f), P(0.10f, 0.78f));
        wings.AddBezier(P(0.10f, 0.78f), P(0.09f, 0.92f), P(0.23f, 0.96f), P(0.33f, 0.86f));
        wings.AddBezier(P(0.33f, 0.86f), P(0.41f, 0.77f), P(0.47f, 0.67f), P(0.47f, 0.55f));
        wings.CloseFigure();

        // Sağ alt kanat
        wings.StartFigure();
        wings.AddBezier(P(0.53f, 0.55f), P(0.70f, 0.58f), P(0.89f, 0.64f), P(0.90f, 0.78f));
        wings.AddBezier(P(0.90f, 0.78f), P(0.91f, 0.92f), P(0.77f, 0.96f), P(0.67f, 0.86f));
        wings.AddBezier(P(0.67f, 0.86f), P(0.59f, 0.77f), P(0.53f, 0.67f), P(0.53f, 0.55f));
        wings.CloseFigure();

        // Arka gölge
        var shadowState = g.Save();
        g.TranslateTransform(ScaleF(0.8f), ScaleF(1.2f));
        using (var sb = new SolidBrush(Color.FromArgb(60, 0, 8, 24)))
            g.FillPath(sb, wings);
        g.Restore(shadowState);

        using (var lg = Grad(r, 55f,
            (0f, Color.FromArgb(245, 255, 255, 255)),
            (0.45f, Color.FromArgb(245, 120, 200, 255)),
            (1f, Color.FromArgb(245, 34, 118, 214))))
            g.FillPath(lg, wings);

        using (var pen = new Pen(Color.FromArgb(110, 6, 40, 92), ScaleF(0.9f)) { LineJoin = LineJoin.Round })
            g.DrawPath(pen, wings);

        // Kanat içi damarlar
        using (var vein = new Pen(Color.FromArgb(70, 255, 255, 255), ScaleF(0.9f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawBezier(vein, P(0.46f, 0.44f), P(0.34f, 0.28f), P(0.22f, 0.18f), P(0.14f, 0.15f));
            g.DrawBezier(vein, P(0.54f, 0.44f), P(0.66f, 0.28f), P(0.78f, 0.18f), P(0.86f, 0.15f));
        }

        // Gövde
        var bodyRect = new RectangleF(P(0.468f, 0.35f).X, P(0.468f, 0.35f).Y, W * 0.064f, H * 0.46f);
        using (var body = new LinearGradientBrush(bodyRect,
            Color.FromArgb(255, 44, 78, 122), Color.FromArgb(255, 8, 22, 46), 90f))
            g.FillEllipse(body, bodyRect);

        // Antenler
        using (var pen = new Pen(Color.FromArgb(230, 8, 22, 46), ScaleF(0.95f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawBezier(pen, P(0.49f, 0.38f), P(0.45f, 0.25f), P(0.40f, 0.16f), P(0.36f, 0.10f));
            g.DrawBezier(pen, P(0.51f, 0.38f), P(0.55f, 0.25f), P(0.60f, 0.16f), P(0.64f, 0.10f));
        }
    }

    // ===== AVATAR =====

    private void DrawAvatarBlock(Graphics g, Rectangle r, int radius)
    {
        // Yumuşak gölge
        using (GraphicsPath sp = RoundedRect(new Rectangle(r.X, r.Y + Scale(2), r.Width, r.Height), radius))
        using (var sb = new SolidBrush(Color.FromArgb(55, 0, 12, 34)))
            g.FillPath(sb, sp);

        using GraphicsPath path = RoundedRect(r, radius);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);

        if (_avatarImage != null)
            DrawImageCover(g, _avatarImage, r);
        else
            DrawDefaultAvatar(g, r);

        // Üstte ve altta hafif iç gölge (derinlik)
        int edge = Math.Max(3, r.Height / 9);
        using (var lg = Grad(new Rectangle(r.X, r.Y, r.Width, edge), 90f,
            (0f, Color.FromArgb(80, 0, 10, 30)),
            (1f, Color.FromArgb(0, 0, 10, 30))))
            g.FillRectangle(lg, r.X, r.Y, r.Width, edge);
        using (var lg = Grad(new Rectangle(r.X, r.Bottom - edge, r.Width, edge), 90f,
            (0f, Color.FromArgb(0, 0, 10, 30)),
            (1f, Color.FromArgb(55, 0, 10, 30))))
            g.FillRectangle(lg, r.X, r.Bottom - edge, r.Width, edge);

        g.Restore(state);

        // Beyaz çerçeve + dış ince hat
        using (var pen = new Pen(Color.FromArgb(235, 255, 255, 255), ScaleF(1.8f)))
            g.DrawPath(pen, path);
        using (GraphicsPath outer = RoundedRect(Rectangle.Inflate(r, 1, 1), radius + 1))
        using (var pen = new Pen(Color.FromArgb(110, 0, 16, 44), 1f))
            g.DrawPath(pen, outer);

        // Çevrimiçi durum noktası (Messenger yeşili)
        DrawPresenceBadge(g, r);
    }

    private static void DrawImageCover(Graphics g, Image img, Rectangle dest)
    {
        if (img.Width <= 0 || img.Height <= 0) return;
        float k = Math.Max((float)dest.Width / img.Width, (float)dest.Height / img.Height);
        int sw = Math.Min(img.Width, (int)Math.Round(dest.Width / k));
        int sh = Math.Min(img.Height, (int)Math.Round(dest.Height / k));
        int sx = Math.Max(0, (img.Width - sw) / 2);
        int sy = Math.Max(0, (img.Height - sh) / 2);
        g.DrawImage(img, dest, new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
    }

    private void DrawDefaultAvatar(Graphics g, Rectangle r)
    {
        using (var lg = Grad(r, 90f,
            (0f, Color.FromArgb(242, 248, 255)),
            (1f, Color.FromArgb(176, 206, 238))))
            g.FillRectangle(lg, r);

        // Yumuşak ışık
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(r.X - r.Width * 0.1f, r.Y - r.Height * 0.45f, r.Width * 1.2f, r.Height * 1.1f);
            using var pg = new PathGradientBrush(p)
            {
                CenterColor = Color.FromArgb(120, 255, 255, 255),
                SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) }
            };
            g.FillPath(pg, p);
        }

        float cx = r.X + r.Width / 2f;
        using (var head = new SolidBrush(Color.FromArgb(175, 100, 132, 172)))
        using (var body = new SolidBrush(Color.FromArgb(155, 86, 118, 160)))
        {
            g.FillEllipse(body, cx - r.Width * 0.36f, r.Y + r.Height * 0.54f, r.Width * 0.72f, r.Height * 0.62f);
            g.FillEllipse(head, cx - r.Width * 0.165f, r.Y + r.Height * 0.21f, r.Width * 0.33f, r.Height * 0.33f);
        }
    }

    private void DrawPresenceBadge(Graphics g, Rectangle avatar)
    {
        int size = Math.Max(7, Math.Min(Scale(20), (int)(avatar.Width * 0.22f)));
        // Rozet, avatarın sağ alt köşesine tam oturacak şekilde içeriden hizalanır;
        // beyaz halkası avatarın beyaz çerçevesiyle birleşir.
        Rectangle badge = new(avatar.Right - size, avatar.Bottom - size, size, size);
        Rectangle shadow = badge;
        shadow.Offset(0, Math.Max(1, Scale(1)));

        using (GraphicsPath sp = RoundedRect(Rectangle.Inflate(shadow, Scale(2), Scale(2)), (size + Scale(4)) / 2))
        using (var sb = new SolidBrush(Color.FromArgb(70, 0, 15, 35)))
            g.FillPath(sb, sp);

        using (GraphicsPath ring = RoundedRect(Rectangle.Inflate(badge, Scale(2), Scale(2)), (size + Scale(4)) / 2))
        using (var rb = new SolidBrush(Color.White))
            g.FillPath(rb, ring);

        using (GraphicsPath bp = RoundedRect(badge, size / 2))
        {
            using (var lg = Grad(badge, 90f,
                (0f, Color.FromArgb(126, 226, 114)),
                (0.55f, Color.FromArgb(58, 184, 62)),
                (1f, Color.FromArgb(30, 142, 40))))
                g.FillPath(lg, bp);

            using (var pen = new Pen(Color.FromArgb(90, 0, 70, 0), 1f))
                g.DrawPath(pen, bp);
        }

        // Küçük parlama
        var gloss = new Rectangle(badge.X + badge.Width / 5, badge.Y + badge.Height / 6,
            badge.Width * 3 / 5, Math.Max(1, badge.Height / 4));
        using var gb = new SolidBrush(Color.FromArgb(120, 255, 255, 255));
        g.FillEllipse(gb, gloss);
    }
}
