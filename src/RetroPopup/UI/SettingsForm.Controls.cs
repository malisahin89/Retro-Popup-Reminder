using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

using RetroPopup.Models;
using RetroPopup.Rendering;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    // ===== ÖZEL KONTROLLER =====

    private sealed class CardPanel : Panel
    {
        private static readonly Font TitleFont = new("Segoe UI Semibold", 10f, FontStyle.Bold);
        private static readonly Font SubtitleFont = new("Segoe UI", 8.8f);

        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;

        public CardPanel()
        {
            DoubleBuffered = true;
            BackColor = BgColor;
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BgColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = PopupRenderer.RoundedRect(bounds, 10))
            using (var brush = new SolidBrush(Color.White))
            using (var pen = new Pen(LineColor))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            if (!string.IsNullOrEmpty(Title))
            {
                TextRenderer.DrawText(g, Title, TitleFont, new Point(18, 14), InkColor,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }

            if (!string.IsNullOrEmpty(Subtitle))
            {
                TextRenderer.DrawText(g, Subtitle, SubtitleFont, new Point(18, 40), MutedColor,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }
        }
    }

    private sealed class NavItem : Control
    {
        private static readonly Font SelectedFont = new("Segoe UI Semibold", 10f, FontStyle.Bold);
        private bool _hover;

        public NavItem(string text)
        {
            Text = text;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 10f);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        public bool Selected { get; set; }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = Selected
                ? Color.FromArgb(232, 241, 252)
                : _hover ? Color.FromArgb(246, 248, 252) : Color.Transparent;

            if (fill.A > 0)
            {
                using var path = PopupRenderer.RoundedRect(bounds, 8);
                using var brush = new SolidBrush(fill);
                g.FillPath(brush, path);
            }

            if (Selected)
            {
                var bar = new Rectangle(6, (Height - 18) / 2, 3, 18);
                using var barPath = PopupRenderer.RoundedRect(bar, 2);
                using var barBrush = new SolidBrush(AccentColor);
                g.FillPath(barBrush, barPath);
            }

            Color textColor = Selected ? Color.FromArgb(0, 88, 168) : InkColor;
            TextRenderer.DrawText(g, Text, Selected ? SelectedFont : Font,
                new Rectangle(20, 0, Width - 26, Height), textColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }
    }

    private sealed class CreditBadge : Control
    {
        private const int PadX = 13;
        private const int AvatarGap = 12;
        private const int PillGap = 6;
        private const int MaxAvatarSize = 36;

        private readonly Font _nameFont;
        private readonly Font _linkFont;
        private readonly Font _linkHoverFont;
        private readonly Font _initialFont;

        private readonly (string Text, string Url)[] _links =
        {
            ("malisahin.com", "https://malisahin.com"),
            ("github.com/malisahin89", "https://github.com/malisahin89"),
        };

        private readonly Rectangle[] _pills;
        private int _hoverPill = -1;
        private bool _hover;

        public CreditBadge()
        {
            _nameFont = new Font("Segoe UI Semibold", 9.4f, FontStyle.Bold);
            _linkFont = new Font("Segoe UI", 8.5f);
            _linkHoverFont = new Font("Segoe UI", 8.5f, FontStyle.Underline);
            _initialFont = new Font("Segoe UI Semibold", 11f, FontStyle.Bold);

            _pills = new Rectangle[_links.Length];

            DoubleBuffered = true;
            Cursor = Cursors.Default;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;

            Height = 60;
            Width = MeasureWidth();
        }

        private static int TextWidth(string text, Font font) =>
            TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;

        private int MeasureWidth()
        {
            int nameWidth = TextWidth("Muhammet Ali ŞAHİN", _nameFont);

            int linksWidth = 0;
            for (int i = 0; i < _links.Length; i++)
            {
                linksWidth += TextWidth(_links[i].Text, _linkFont) + 18;
                if (i > 0) linksWidth += PillGap;
            }

            return PadX + MaxAvatarSize + AvatarGap + Math.Max(nameWidth, linksWidth) + PadX;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var card = PopupRenderer.RoundedRect(bounds, 12))
            {
                using (var lg = new LinearGradientBrush(bounds,
                    Color.FromArgb(253, 254, 255),
                    _hover ? Color.FromArgb(240, 246, 253) : Color.FromArgb(245, 248, 253), 90f))
                    g.FillPath(lg, card);

                using (var pen = new Pen(_hover ? Color.FromArgb(196, 214, 236) : LineColor))
                    g.DrawPath(pen, card);
            }

            // --- Monogram rozeti ---
            int avatarSize = Math.Min(MaxAvatarSize, Height - 14);
            var avatar = new Rectangle(PadX, (Height - avatarSize) / 2, avatarSize, avatarSize);

            using (var lg = new LinearGradientBrush(avatar,
                Color.FromArgb(72, 162, 242), Color.FromArgb(0, 92, 186), 90f))
                g.FillEllipse(lg, avatar);

            var state = g.Save();
            using (var clip = new GraphicsPath())
            {
                clip.AddEllipse(avatar);
                g.SetClip(clip, CombineMode.Intersect);
                using (var gloss = new LinearGradientBrush(avatar,
                    Color.FromArgb(120, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                    g.FillRectangle(gloss, avatar);
            }
            g.Restore(state);

            using (var pen = new Pen(Color.FromArgb(110, 255, 255, 255), 1f))
                g.DrawEllipse(pen, Rectangle.Inflate(avatar, -1, -1));

            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var brush = new SolidBrush(Color.White))
                g.DrawString("MŞ", _initialFont, brush,
                    new RectangleF(avatar.X, avatar.Y - 1.5f, avatar.Width, avatar.Height), sf);

            // Çevrimiçi noktası (Messenger yeşili)
            int dot = Math.Max(9, (int)Math.Round(avatarSize * 0.28f));
            var presence = new Rectangle(avatar.Right - dot, avatar.Bottom - dot, dot, dot);
            using (var ring = new SolidBrush(Color.White))
                g.FillEllipse(ring, Rectangle.Inflate(presence, 2, 2));
            using (var lg = new LinearGradientBrush(presence,
                Color.FromArgb(126, 226, 114), Color.FromArgb(30, 142, 40), 90f))
                g.FillEllipse(lg, presence);

            // --- İsim ve bağlantılar ---
            int textX = avatar.Right + AvatarGap;
            int textW = Math.Max(10, Width - textX - PadX);

            int pillHeight = Math.Max(18, (int)Math.Round(Height * 0.34f));
            int pillsY = Height - pillHeight - 9;
            int nameHeight = 17;
            int nameY = Math.Max(4, pillsY - nameHeight - 2);

            TextRenderer.DrawText(g, "Muhammet Ali ŞAHİN", _nameFont,
                new Rectangle(textX, nameY, textW, nameHeight), InkColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            int x = textX;
            for (int i = 0; i < _links.Length; i++)
            {
                int pillWidth = Math.Min(TextWidth(_links[i].Text, _linkFont) + 18, textX + textW - x);
                _pills[i] = new Rectangle(x, pillsY, pillWidth, pillHeight);
                DrawPill(g, _pills[i], _links[i].Text, _hoverPill == i);
                x += pillWidth + PillGap;
            }
        }

        private void DrawPill(Graphics g, Rectangle r, string text, bool hover)
        {
            using var path = PopupRenderer.RoundedRect(r, r.Height / 2);
            using (var brush = new SolidBrush(hover ? Color.FromArgb(228, 240, 253) : Color.FromArgb(240, 245, 252)))
                g.FillPath(brush, path);
            using (var pen = new Pen(hover ? Color.FromArgb(140, 186, 230) : Color.FromArgb(214, 224, 238)))
                g.DrawPath(pen, path);

            TextRenderer.DrawText(g, text, hover ? _linkHoverFont : _linkFont, r,
                hover ? Color.FromArgb(0, 82, 158) : AccentColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private int PillAt(Point point) => Array.FindIndex(_pills, r => r.Contains(point));

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            _hoverPill = -1;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = PillAt(e.Location);
            if (index != _hoverPill)
            {
                _hoverPill = index;
                Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int index = PillAt(e.Location);
                if (index >= 0) OpenUrl(_links[index].Url);
            }
            base.OnMouseClick(e);
        }

        private static void OpenUrl(string url)
        {
            try
            {
                System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch { }
        }
    }

    private sealed class RoundedButton : Button
    {
        private static readonly Font ButtonDefaultFont = new("Segoe UI", 9.5f);
        private bool _hover;

        public RoundedButton()
        {
            Font = ButtonDefaultFont;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            // Düğmeler her zaman beyaz kart/footer zemini üzerinde durur; köşe
            // bölgeleri bu opak renkle boyanır (şeffaf arka plan maliyeti yok).
            BackColor = Color.White;
        }

        public int CornerRadius { get; set; } = 8;
        public Color FillColor { get; set; } = Color.White;
        public Color HoverFillColor { get; set; } = Color.White;
        public Color BorderColor { get; set; } = Color.Transparent;
        public Color TextColor { get; set; } = Color.Black;

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            // Button varsayılan olarak Opaque=true gelir; bu yüzden WinForms
            // OnPaintBackground'i çağırmaz. Yuvarlak path dışında kalan köşeleri
            // her boyamada temizlemezsek arka tampondan eski pikseller
            // (renkli ClearType izleri vb.) sızar.
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using var path = PopupRenderer.RoundedRect(bounds, CornerRadius);

            using (var brush = new SolidBrush(_hover ? HoverFillColor : FillColor))
                g.FillPath(brush, path);

            if (BorderColor.A > 0)
            {
                using var pen = new Pen(BorderColor);
                g.DrawPath(pen, path);
            }

            TextRenderer.DrawText(g, Text, Font, bounds, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private sealed class ColorSwatch : Control
    {
        private Color _value = Color.White;
        private bool _hover;

        public ColorSwatch()
        {
            Height = 30;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        public event EventHandler? ValueChanged;

        public Color Value
        {
            get => _value;
            set { _value = value; Invalidate(); }
        }

        public string Hex
        {
            get => $"#{_value.R:X2}{_value.G:X2}{_value.B:X2}";
            set { _value = PopupRenderer.ParseColor(value, Color.White); Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = PopupRenderer.RoundedRect(bounds, 7))
            using (var brush = new SolidBrush(_value))
            using (var pen = new Pen(_hover ? AccentColor : Color.FromArgb(205, 212, 222), _hover ? 1.6f : 1f))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }

            int luminance = (_value.R * 299 + _value.G * 587 + _value.B * 114) / 1000;
            Color textColor = luminance > 150 ? Color.FromArgb(40, 50, 65) : Color.White;

            TextRenderer.DrawText(g, Hex, Font, bounds, textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void OnClick(EventArgs e)
        {
            using var dialog = new ColorDialog
            {
                Color = _value,
                FullOpen = true,
                AnyColor = true,
                SolidColorOnly = false,
            };

            if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            {
                _value = dialog.Color;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }

            base.OnClick(e);
        }
    }

    private sealed class BufferedListBox : ListBox
    {
        public BufferedListBox()
        {
            DoubleBuffered = true;
        }
    }

    private sealed class PreviewPanel : Panel
    {
        public PopupConfig Config = null!;
        public Image? Avatar;
        public List<PopupActionItem>? Actions;
        public List<PopupSnoozeItem>? Snoozes;

        public PreviewPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.FromArgb(246, 248, 251);
            SetStyle(ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Color.FromArgb(246, 248, 251));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Config is null || Width < 80 || Height < 80) return;

            const int pad = 20;
            float factor = Math.Min(
                (Width - pad * 2f) / Config.Width,
                (Height - pad * 2f) / Config.Height);
            factor = Math.Clamp(factor, 0.12f, 1f);

            int width = Math.Max(1, (int)Math.Round(Config.Width * factor));
            int height = Math.Max(1, (int)Math.Round(Config.Height * factor));
            int x = (Width - width) / 2;
            int y = (Height - height) / 2;

            var state = g.Save();
            g.TranslateTransform(x, y);

            var renderer = new PopupRenderer(Config, Avatar, new Size(width, height), factor);
            if (Actions != null)
                renderer.SetItems(Actions, Snoozes ?? new List<PopupSnoozeItem>());
            renderer.Draw(g);

            g.Restore(state);
        }
    }
}
