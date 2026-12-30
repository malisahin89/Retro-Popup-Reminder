using System;
using System.Drawing;
using System.Windows.Forms;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    // ===== KÜÇÜK YARDIMCILAR =====

    // Ortak yazı tipleri: her kontrol için yeni GDI nesnesi üretmek (ve dil değişiminde sızdırmak) yerine paylaşılır.
    private static readonly Font UiFontBody = new("Segoe UI", 9.5f);
    private static readonly Font UiFontSmall = new("Segoe UI", 9f);

    private sealed class ScrollSectionPanel : Panel
    {
        public ScrollSectionPanel()
        {
            DoubleBuffered = true;
            AutoScroll = true;
            BackColor = BgColor;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(BgColor);
        }
    }

    private static TableLayoutPanel MakeRows(params int[] heights)
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = heights.Length,
            Margin = Padding.Empty,
            BackColor = Color.White,
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int height in heights)
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        return table;
    }

    private static void AddRow(TableLayoutPanel layout, int row, string label, Control input)
    {
        var caption = new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = InkColor,
            BackColor = Color.White,
            Font = UiFontBody,
            Margin = new Padding(0, 0, 10, 0),
        };
        layout.Controls.Add(caption, 0, row);

        input.Margin = input is CheckBox ? Padding.Empty : new Padding(0, 8, 0, 8);
        layout.Controls.Add(input, 1, row);
    }

    private static CardPanel MakeCard(string title, string subtitle, Control content, int contentHeight)
    {
        int top = string.IsNullOrEmpty(subtitle) ? 50 : 70;
        var card = new CardPanel
        {
            Title = title,
            Subtitle = subtitle,
            Height = top + contentHeight + 16,
            Margin = new Padding(0, 0, 0, 14),
            Padding = new Padding(18, top, 18, 16),
        };
        content.Dock = DockStyle.Fill;
        card.Controls.Add(content);
        return card;
    }

    /// <summary>
    /// Kartları dikey olarak kaydıran bölüm kabuğu. Kaydırma davranışı için
    /// TableLayoutPanel yerine çift arabellekli düz bir Panel kullanılır; içerik
    /// ayrı bir otomatik boyutlanan tabloda durur.
    /// </summary>
    private static Control MakeSection(params Control[] cards)
    {
        var scroll = new ScrollSectionPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(0, 0, 4, 0),
        };

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = cards.Length,
            BackColor = BgColor,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < cards.Length; i++)
        {
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cards[i].Dock = DockStyle.Top;
            if (i == cards.Length - 1)
                cards[i].Margin = Padding.Empty;
            content.Controls.Add(cards[i], 0, i);
        }

        scroll.Controls.Add(content);
        return scroll;
    }

    private static Control MakePathRow(TextBox box, params Button[] buttons)
    {
        var row = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1 + buttons.Length,
            RowCount = 1,
            Margin = Padding.Empty,
            BackColor = Color.White,
        };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        box.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        box.Margin = new Padding(0, 0, 8, 0);
        row.Controls.Add(box, 0, 0);

        for (int i = 0; i < buttons.Length; i++)
        {
            bool last = i == buttons.Length - 1;
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, buttons[i].Width + (last ? 0 : 8)));
            buttons[i].Anchor = AnchorStyles.Left | AnchorStyles.Right;
            buttons[i].Margin = new Padding(0, 0, last ? 0 : 8, 0);
            row.Controls.Add(buttons[i], i + 1, 0);
        }
        return row;
    }

    private static TextBox MakeTextBox()
    {
        return new TextBox
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Font = UiFontBody,
            BorderStyle = BorderStyle.FixedSingle,
        };
    }

    private static ComboBox MakeCombo(string[] items)
    {
        var combo = new ComboBox
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiFontBody,
        };
        combo.Items.AddRange(items);
        return combo;
    }

    private static NumericUpDown MakeNumber(decimal min, decimal max, decimal step, int decimals)
    {
        return new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Increment = step,
            DecimalPlaces = decimals,
            Width = 140,
            Anchor = AnchorStyles.Left,
            Font = UiFontBody,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Left,
        };
    }

    private static CheckBox MakeCheck(string text)
    {
        return new CheckBox
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Font = UiFontBody,
            ForeColor = InkColor,
        };
    }

    private ColorSwatch MakeSwatch()
    {
        var swatch = new ColorSwatch { Anchor = AnchorStyles.Left | AnchorStyles.Right, Height = 30 };
        HookLive(swatch);
        return swatch;
    }

    private static RoundedButton MakeSmallButton(string text, int width)
    {
        return new RoundedButton
        {
            Text = text,
            Width = width,
            Height = 28,
            FillColor = Color.FromArgb(247, 249, 252),
            HoverFillColor = Color.FromArgb(238, 243, 250),
            BorderColor = LineColor,
            TextColor = InkColor,
            Font = UiFontSmall,
        };
    }

    private static decimal Clamp(decimal value, NumericUpDown control) =>
        Math.Min(control.Maximum, Math.Max(control.Minimum, value));

    private static decimal ClampFloat(float value, NumericUpDown control, decimal fallback)
    {
        if (float.IsNaN(value) || float.IsInfinity(value)) return fallback;
        if (value >= (float)control.Maximum) return control.Maximum;
        if (value <= (float)control.Minimum) return control.Minimum;
        return Clamp((decimal)value, control);
    }
}
