using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using RetroPopup.Properties;

using RetroPopup.Models;

namespace RetroPopup.Rendering;

/// <summary>
/// Popup'ı istenen boyut ve ölçekte çizen paylaşılan katman.
/// Hem masaüstü popup'ı hem de ayarlar penceresindeki canlı önizleme kullanır.
/// Her tema kendi renk paleti, tipografisi, cam/parlama katmanları ve
/// düğme stilleriyle ayrı ayrı işlenir.
/// </summary>
public sealed partial class PopupRenderer
{
    private readonly PopupConfig _config;
    private readonly Image? _avatarImage;
    private readonly Size _size;
    private readonly float _scale;

    private static readonly HashSet<string> InstalledFonts = LoadInstalledFonts();

    public PopupRenderer(PopupConfig config, Image? avatarImage, Size size, float scale)
    {
        _config = config;
        _avatarImage = avatarImage;
        _size = new Size(Math.Max(1, size.Width), Math.Max(1, size.Height));
        _scale = scale <= 0f ? 1f : scale;
    }

    public bool HoverClose { get; set; }
    public bool HoverButton { get; set; }
    public bool HoverSnooze { get; set; }
    public bool HoverSnooze2 { get; set; }
    public bool ShowSnooze { get; set; }
    public string SnoozeText { get; set; } = Strings.Get("SnoozeButtonDefault");
    public string SnoozeText2 { get; set; } = string.Empty;
    public bool BlurEnabled { get; set; }

    public Size Size => _size;

    // ===== YERLEŞİM =====

    private int Pad => Scale(15);

    private Rectangle Card =>
        new(Pad, Pad, Math.Max(8, _size.Width - Pad * 2), Math.Max(8, _size.Height - Pad * 2));

    private int CardRadius
    {
        get
        {
            int max = Math.Max(0, Math.Min(Card.Width, Card.Height) / 2);
            int r = Math.Clamp(Scale(_config.Radius), 0, max);
            return _config.Theme switch
            {
                "Windows 8" => Math.Min(r, Scale(3)),
                "Windows XP" => Math.Min(r, Scale(12)),
                "Windows 10" => Math.Min(r, Scale(14)),
                _ => r
            };
        }
    }

    public Rectangle CloseRect
    {
        get
        {
            Rectangle card = Card;
            int s = Scale(26);
            return new Rectangle(card.Right - s - Scale(12), card.Y + Scale(11), s, s);
        }
    }

    private int ActionAreaWidth => Math.Min(Scale(SnoozeCount >= 2 ? 360 : 300), Card.Width - Scale(40));

    private int SnoozeCount => !ShowSnooze ? 0 : string.IsNullOrEmpty(SnoozeText2) ? 1 : 2;

    private int SnoozeButtonWidth => SnoozeCount >= 2
        ? Scale(92)
        : Math.Min(Scale(132), (int)(ActionAreaWidth * 0.42f));

    private int SnoozeGap => Scale(6);

    private int SnoozeAreaWidth => SnoozeCount * (SnoozeButtonWidth + SnoozeGap);

    private int ActionButtonWidth
    {
        get
        {
            int width = SnoozeCount > 0 ? ActionAreaWidth - SnoozeAreaWidth : ActionAreaWidth;
            return Math.Max(Scale(80), width);
        }
    }

    public Rectangle ButtonRect
    {
        get
        {
            Rectangle card = Card;
            int h = Scale(34);
            return new Rectangle(card.X + Scale(20), card.Bottom - Scale(46), ActionButtonWidth, h);
        }
    }

    public Rectangle SnoozeRect
    {
        get
        {
            if (SnoozeCount < 1) return Rectangle.Empty;
            Rectangle button = ButtonRect;
            return new Rectangle(button.Right + SnoozeGap, button.Y, SnoozeButtonWidth, button.Height);
        }
    }

    public Rectangle SnoozeRect2
    {
        get
        {
            if (SnoozeCount < 2) return Rectangle.Empty;
            Rectangle first = SnoozeRect;
            return new Rectangle(first.Right + SnoozeGap, first.Y, SnoozeButtonWidth, first.Height);
        }
    }

    private Rectangle AvatarRect(Rectangle card)
    {
        int size = Math.Min(Scale(104), Math.Max(Scale(40), card.Height - Scale(132)));
        return new Rectangle(card.X + Scale(20), card.Y + Scale(64), size, size);
    }

    private Color Primary => ParseColor(_config.ColorPrimary, Color.FromArgb(0, 102, 174));
    private Color Secondary => ParseColor(_config.ColorSecondary, Color.FromArgb(0, 76, 139));
    private Color Accent => ParseColor(_config.ColorAccent, Color.FromArgb(0, 120, 215));

    public static bool ThemeUsesBlur(string? theme) =>
        theme == "Glass Aero" || theme == "Windows Vista" || theme == "Windows 7";

    public static string ResolveImagePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;
        path = path.Trim();
        if (Path.IsPathRooted(path)) return path;
        return Path.Combine(AppContext.BaseDirectory, path);
    }

    public const string DefaultImageKey = "default";
    private const string DefaultImageResource = "RetroPopup.queen.jpeg";

    private static Image? LoadDefaultImage()
    {
        try
        {
            using var stream = typeof(PopupRenderer).Assembly.GetManifestResourceStream(DefaultImageResource);
            if (stream == null) return null;
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            ms.Position = 0;
            using var img = Image.FromStream(ms);
            return new Bitmap(img);
        }
        catch
        {
            return null;
        }
    }

    public static Image? LoadImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;

        string trimmed = path.Trim();
        if (string.Equals(trimmed, DefaultImageKey, StringComparison.OrdinalIgnoreCase))
            return LoadDefaultImage();

        string resolved = ResolveImagePath(trimmed);
        if (File.Exists(resolved))
        {
            try { return Image.FromFile(resolved); } catch { return null; }
        }

        // Eski yapılandırmalarda "queen.jpg" veya "queen.jpeg" yazıyorsa gömülü varsayılan resme düş.
        string fileName = Path.GetFileName(trimmed);
        if (string.Equals(fileName, "queen.jpg", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(fileName, "queen.jpeg", StringComparison.OrdinalIgnoreCase))
            return LoadDefaultImage();

        return null;
    }

    // ===== ANA ÇİZİM =====

    public void Draw(Graphics g)
    {
        var oldSmoothing = g.SmoothingMode;
        var oldPixel = g.PixelOffsetMode;
        var oldHint = g.TextRenderingHint;
        var oldInterp = g.InterpolationMode;

        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        Rectangle card = Card;
        int radius = CardRadius;
        using GraphicsPath path = RoundedRect(card, radius);

        DrawShadow(g, card, radius);
        DrawThemeBackground(g, card, path, radius);

        var state = g.Save();
        g.SetClip(path, CombineMode.Intersect);
        DrawContent(g, card);
        g.Restore(state);

        DrawThemeBorder(g, card, radius);

        g.SmoothingMode = oldSmoothing;
        g.PixelOffsetMode = oldPixel;
        g.TextRenderingHint = oldHint;
        g.InterpolationMode = oldInterp;
    }

    private void DrawShadow(Graphics g, Rectangle card, int radius)
    {
        int spread = Math.Max(4, Scale(15));
        int offset = Math.Max(1, Scale(3));
        bool light = _config.Theme == "Windows 10";
        Color tint = light ? Color.FromArgb(60, 24, 40, 72) : Color.FromArgb(90, 0, 8, 24);

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;

        for (int i = spread; i >= 1; i--)
        {
            double t = 1.0 - (double)i / spread;
            int alpha = (int)(tint.A * Math.Pow(t, 1.6) * 0.42);
            if (alpha <= 0) continue;

            Rectangle r = Rectangle.Inflate(card, i, i);
            r.Offset(0, offset);
            using GraphicsPath p = RoundedRect(r, radius + i);
            using Pen pen = new(Color.FromArgb(alpha, tint), 2.2f) { LineJoin = LineJoin.Round };
            g.DrawPath(pen, p);
        }

        // Zemine yakın yumuşak temas gölgesi
        Rectangle contact = Rectangle.Inflate(card, Scale(2), Scale(2));
        contact.Offset(0, Scale(4));
        using (GraphicsPath cp = RoundedRect(contact, radius + Scale(2)))
        using (SolidBrush cb = new(Color.FromArgb(light ? 26 : 40, tint)))
            g.FillPath(cb, cp);

        g.Restore(state);
    }

    // ===== METİN =====

    private void DrawText(Graphics g, string? text, Font font, Color color, RectangleF rect,
        StringFormat format, bool shadow)
    {
        if (string.IsNullOrEmpty(text)) return;

        if (shadow)
        {
            var shadowRect = rect;
            shadowRect.Offset(Scale(1), Scale(1));
            using var sb = new SolidBrush(Color.FromArgb(95, 0, 6, 20));
            g.DrawString(text, font, sb, shadowRect, format);
        }

        using var brush = new SolidBrush(color);
        g.DrawString(text, font, brush, rect, format);
    }

    private static StringFormat SingleLine() => new()
    {
        Trimming = StringTrimming.EllipsisCharacter,
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap
    };

    private static StringFormat Wrapped() => new()
    {
        Trimming = StringTrimming.EllipsisWord,
        Alignment = StringAlignment.Near,
        LineAlignment = StringAlignment.Near
    };

    // ===== YARDIMCILAR =====

    private static HashSet<string> LoadInstalledFonts()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (FontFamily family in FontFamily.Families)
                set.Add(family.Name);
        }
        catch { }
        return set;
    }

    private static string PickFont(params string[] candidates)
    {
        foreach (string candidate in candidates)
            if (InstalledFonts.Contains(candidate)) return candidate;
        return candidates[^1];
    }

    private static LinearGradientBrush Grad(Rectangle r, float angle, params (float Pos, Color Color)[] stops) =>
        Grad(new RectangleF(r.X, r.Y, r.Width, r.Height), angle, stops);

    private static LinearGradientBrush Grad(RectangleF r, float angle, params (float Pos, Color Color)[] stops)
    {
        var positions = new List<float>(stops.Length + 2);
        var colors = new List<Color>(stops.Length + 2);

        if (stops[0].Pos > 0f)
        {
            positions.Add(0f);
            colors.Add(stops[0].Color);
        }

        foreach (var stop in stops)
        {
            positions.Add(Math.Clamp(stop.Pos, 0f, 1f));
            colors.Add(stop.Color);
        }

        if (positions[^1] < 1f)
        {
            positions.Add(1f);
            colors.Add(colors[^1]);
        }

        var brush = new LinearGradientBrush(r, stops[0].Color, stops[^1].Color, angle);
        var blend = new ColorBlend(positions.Count)
        {
            Positions = positions.ToArray(),
            Colors = colors.ToArray()
        };
        brush.InterpolationColors = blend;
        return brush;
    }

    private static Color Mix(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)Math.Round(a.A + (b.A - a.A) * t),
            (int)Math.Round(a.R + (b.R - a.R) * t),
            (int)Math.Round(a.G + (b.G - a.G) * t),
            (int)Math.Round(a.B + (b.B - a.B) * t));
    }

    private static Color Lighten(Color c, int amount)
    {
        return Color.FromArgb(c.A,
            Math.Min(255, c.R + amount),
            Math.Min(255, c.G + amount),
            Math.Min(255, c.B + amount));
    }

    public static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        try
        {
            var h = hex.Trim().TrimStart('#');
            if (h.Length == 6)
                return Color.FromArgb(255,
                    int.Parse(h.Substring(0, 2), System.Globalization.NumberStyles.HexNumber),
                    int.Parse(h.Substring(2, 2), System.Globalization.NumberStyles.HexNumber),
                    int.Parse(h.Substring(4, 2), System.Globalization.NumberStyles.HexNumber));
            if (h.Length == 8)
                return Color.FromArgb(
                    int.Parse(h.Substring(0, 2), System.Globalization.NumberStyles.HexNumber),
                    int.Parse(h.Substring(2, 2), System.Globalization.NumberStyles.HexNumber),
                    int.Parse(h.Substring(4, 2), System.Globalization.NumberStyles.HexNumber),
                    int.Parse(h.Substring(6, 2), System.Globalization.NumberStyles.HexNumber));
        }
        catch { }
        return fallback;
    }

    public static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = Math.Max(2, radius * 2);
        d = Math.Min(d, Math.Min(r.Width, r.Height));
        GraphicsPath p = new();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private int Scale(int baseValue) => (int)Math.Round(baseValue * _scale);
    private float ScaleF(float baseValue) => baseValue * _scale;
    private float ScaleFont(float baseSize) => Math.Max(7f, baseSize * _scale);
}
