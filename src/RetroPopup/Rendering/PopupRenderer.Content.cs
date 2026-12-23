using System.Drawing;
using System.Drawing.Drawing2D;

namespace RetroPopup.Rendering;

public sealed partial class PopupRenderer
{
    private void DrawContent(Graphics g, Rectangle card)
    {
        TextPalette pal = GetPalette();
        Rectangle close = CloseRect;

        // --- İkon ---
        if (_config.Theme == "Windows 8")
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
            if (_config.Theme == "Classic MSN")
            {
                DrawButterfly(g, icon);
            }
            else
            {
                (Color top, Color bottom, Color line) = _config.Theme switch
                {
                    "Windows XP" => (Color.FromArgb(255, 248, 224), Color.FromArgb(255, 178, 64), Color.FromArgb(140, 82, 0)),
                    "Windows 10" => (Color.FromArgb(86, 168, 244), Color.FromArgb(12, 96, 196), Color.FromArgb(200, 255, 255, 255)),
                    "Windows Vista" => (Color.FromArgb(255, 255, 255), Color.FromArgb(190, 222, 248), Color.FromArgb(88, 132, 176)),
                    "Windows 7" => (Color.FromArgb(255, 255, 255), Color.FromArgb(196, 226, 250), Color.FromArgb(80, 126, 172)),
                    "Glass Aero" => (Color.FromArgb(255, 255, 255), Color.FromArgb(206, 222, 240), Color.FromArgb(96, 116, 140)),
                    _ => (Color.FromArgb(255, 255, 255), Color.FromArgb(198, 226, 252), Color.FromArgb(30, 88, 156)),
                };
                DrawEnvelope(g, icon, top, bottom, line);
            }
        }

        // --- Başlık ---
        string titleFamily = _config.Theme is "Windows XP" or "Classic MSN"
            ? PickFont("Tahoma", "Segoe UI")
            : PickFont("Segoe UI Semibold", "Segoe UI");
        var titleRect = new RectangleF(
            card.X + Scale(66), card.Y + Scale(12),
            Math.Max(Scale(40), close.X - (card.X + Scale(66)) - Scale(6)), Scale(30));
        using (Font titleFont = new(titleFamily, ScaleFont(_config.FontSizeTitle), FontStyle.Bold))
        using (StringFormat sf = SingleLine())
            DrawText(g, _config.Title, titleFont, pal.Title, titleRect, sf, pal.Shadow);

        // --- Kapatma düğmesi ---
        DrawCloseButton(g, close, HoverClose, pal);

        // --- Yerleşim (küçük yüksekliklerde sıkıştırılmış düzen) ---
        Rectangle button = ButtonRect;
        int contentTop = card.Y + Scale(52) + Scale(8);
        int contentBottom = button.Y - Scale(6);
        int available = Math.Max(Scale(24), contentBottom - contentTop);
        bool compact = available < Scale(108);

        Rectangle avatar = compact
            ? new Rectangle(card.X + Scale(20), contentTop,
                Math.Clamp(available, Scale(24), Scale(96)), Math.Clamp(available, Scale(24), Scale(96)))
            : AvatarRect(card);

        int avatarRadius = _config.Theme switch
        {
            "Windows XP" => Scale(5),
            "Windows 8" => Scale(2),
            _ => Scale(8)
        };
        DrawAvatarBlock(g, avatar, avatarRadius);

        // --- İsim ve mesaj ---
        string bodyFamily = _config.Theme is "Windows XP" or "Classic MSN"
            ? PickFont("Tahoma", "Segoe UI")
            : PickFont("Segoe UI", "Tahoma");

        int textX = avatar.Right + Scale(18);
        int textW = Math.Max(Scale(50), card.Right - Scale(20) - textX);

        RectangleF nameRect;
        RectangleF msgRect;
        float nameSize;
        float msgSize;
        if (compact)
        {
            int nameH = Math.Max(Scale(14), available / 2);
            nameRect = new RectangleF(textX, contentTop - Scale(1), textW, nameH);
            int msgY = contentTop + nameH - Scale(2);
            msgRect = new RectangleF(textX, msgY, textW, Math.Max(Scale(10), contentBottom - msgY));
            nameSize = ScaleFont(Math.Min(_config.FontSizeName, 18f));
            msgSize = ScaleFont(Math.Min(_config.FontSizeMessage, 14f));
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

        using (Font nameFont = new(bodyFamily, nameSize, FontStyle.Bold))
        using (Font msgFont = new(bodyFamily, msgSize, FontStyle.Regular))
        using (StringFormat nameFmt = SingleLine())
        using (StringFormat msgFmt = Wrapped())
        {
            DrawText(g, _config.Name, nameFont, pal.Name, nameRect, nameFmt, pal.Shadow);
            DrawText(g, _config.Message, msgFont, pal.Message, msgRect, msgFmt, pal.Shadow);
        }

        // --- Eylem düğmesi ---
        DrawActionButton(g, button, HoverButton, pal, _config.ButtonText ?? string.Empty);

        // --- Ertele düğmeleri (hatırlatıcı popup'larında) ---
        if (ShowSnooze)
        {
            Rectangle snooze = SnoozeRect;
            if (!snooze.IsEmpty)
                DrawActionButton(g, snooze, HoverSnooze, pal, SnoozeText);

            Rectangle snooze2 = SnoozeRect2;
            if (!snooze2.IsEmpty)
                DrawActionButton(g, snooze2, HoverSnooze2, pal, SnoozeText2);
        }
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
