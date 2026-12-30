using System;
using System.Drawing;
using System.Windows.Forms;
using RetroPopup.Properties;

namespace RetroPopup.UI;

/// <summary>Üç veya daha fazla seçenekli karar diyalogları için küçük yardımcı form.</summary>
internal static class ChoiceDialog
{
    /// <summary>Seçenek dizisindeki indeksi döner; vazgeçilirse -1.</summary>
    public static int Show(IWin32Window? owner, string title, string message, params string[] options)
    {
        using var form = new Form
        {
            Text = title,
            Font = new Font("Segoe UI", 9.5f),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Color.White,
        };

        int width = 470;
        int y = 18;
        var label = new Label
        {
            Text = message,
            Location = new Point(18, y),
            Size = new Size(width - 52, 0),
            AutoSize = true,
            MaximumSize = new Size(width - 52, 0),
            ForeColor = Color.FromArgb(32, 45, 64),
        };
        form.Controls.Add(label);

        int labelHeight = TextRenderer.MeasureText(message, label.Font,
            new Size(width - 52, int.MaxValue), TextFormatFlags.WordBreak).Height;
        label.Height = Math.Max(24, labelHeight + 6);
        y += label.Height + 16;

        int selected = -1;
        for (int i = 0; i < options.Length; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = options[i],
                Location = new Point(18, y),
                Size = new Size(width - 52, 34),
                FlatStyle = FlatStyle.System,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9.5f),
            };
            button.Click += (_, _) =>
            {
                selected = index;
                form.DialogResult = DialogResult.OK;
                form.Close();
            };
            form.Controls.Add(button);
            y += 40;
        }

        y += 6;
        var cancel = new Button
        {
            Text = Strings.Get("BtnCancel"),
            Location = new Point(width - 52 - 110, y),
            Size = new Size(110, 32),
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.Cancel,
        };
        form.Controls.Add(cancel);
        form.CancelButton = cancel;
        form.ClientSize = new Size(width, y + 34 + 18);

        var result = owner != null ? form.ShowDialog(owner) : form.ShowDialog();
        return result == DialogResult.OK ? selected : -1;
    }
}
