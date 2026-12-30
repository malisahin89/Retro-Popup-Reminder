using System;
using System.Drawing;
using System.Windows.Forms;
using RetroPopup.Properties;

namespace RetroPopup.UI;

/// <summary>Preset adı girmek için satır içi doğrulamalı küçük diyalog.</summary>
internal static class PresetNameDialog
{
    public static string? Show(IWin32Window? owner, string title, string label, string initial,
        Func<string, string?> validate)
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
            ClientSize = new Size(420, 174),
        };

        var caption = new Label
        {
            Text = label,
            Location = new Point(16, 16),
            AutoSize = true,
            ForeColor = Color.FromArgb(32, 45, 64),
        };
        var textBox = new TextBox
        {
            Location = new Point(16, 42),
            Size = new Size(388, 26),
            Font = new Font("Segoe UI", 9.5f),
            Text = initial ?? string.Empty,
        };
        var errorLabel = new Label
        {
            Location = new Point(16, 76),
            Size = new Size(388, 20),
            ForeColor = Color.FromArgb(190, 45, 45),
            Font = new Font("Segoe UI", 8.8f),
            Text = string.Empty,
        };
        var ok = new Button
        {
            Text = Strings.Get("BtnOk"),
            Location = new Point(224, 124),
            Size = new Size(84, 32),
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.OK,
        };
        var cancel = new Button
        {
            Text = Strings.Get("BtnCancel"),
            Location = new Point(316, 124),
            Size = new Size(88, 32),
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.Cancel,
        };

        void Validate()
        {
            string trimmed = textBox.Text.Trim();
            string? error = validate(trimmed);
            errorLabel.Text = error ?? string.Empty;
            ok.Enabled = error == null;
        }

        textBox.TextChanged += (_, _) => Validate();
        form.Controls.AddRange(new Control[] { caption, textBox, errorLabel, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        Validate();
        textBox.SelectAll();

        var result = owner != null ? form.ShowDialog(owner) : form.ShowDialog();
        if (result != DialogResult.OK) return null;
        string value = textBox.Text.Trim();
        return validate(value) == null ? value : null;
    }
}
