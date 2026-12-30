using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using RetroPopup.Models;
using RetroPopup.Properties;
using RetroPopup.Services;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    private void ExportToFile(List<Guid>? selectedReminderIds = null)
    {
        using var dialog = new ExportOptionsDialog(this, selectedReminderIds);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (dialog.ResultRequest == null) return;

        ExportResult result;
        try
        {
            result = TransferService.BuildExport(_store, _config, dialog.ResultRequest);
        }
        catch
        {
            MessageBox.Show(this, Strings.Get("TransferError_ApplyFailed"), Strings.Get("Transfer_ErrorTitle"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var save = new SaveFileDialog
        {
            Title = Strings.Get("Dialog_ExportSaveTitle"),
            Filter = Strings.Get("FileFilter_Json") + "|" + Strings.Get("FileFilter_AllFiles"),
            DefaultExt = "json",
            FileName = $"retropopup-export-{DateTime.Now:yyyyMMdd-HHmmss}.json",
            OverwritePrompt = true,
        };
        if (save.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            string json = TransferService.Serialize(result.Envelope);
            File.WriteAllText(save.FileName, json, new UTF8Encoding(false));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, Strings.Get("Msg_ExportWriteErrorBody", ex.Message),
                Strings.Get("Transfer_ErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string summary = Strings.Get("Msg_ExportSuccessBody",
            result.Envelope.Reminders.Count,
            result.Envelope.Presets.Count,
            result.Envelope.Tags.Count);
        var report = result.Dependencies;
        if (report.AddedAny || report.HasSkipped)
        {
            summary += Environment.NewLine + Strings.Get("Msg_ExportDependenciesSummary",
                report.AddedReminderIds.Count + report.AddedPresetIds.Count + report.AddedTagIds.Count,
                report.SkippedSourceRefs.Count + report.SkippedPresetRefs.Count + report.SkippedTagRefs.Count);
        }
        MessageBox.Show(this, summary, Strings.Get("Msg_ExportSuccessTitle"),
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ImportFromFile()
    {
        using var open = new OpenFileDialog
        {
            Title = Strings.Get("Dialog_ImportOpenTitle"),
            Filter = Strings.Get("FileFilter_Json") + "|" + Strings.Get("FileFilter_AllFiles"),
            CheckFileExists = true,
        };
        if (open.ShowDialog(this) != DialogResult.OK) return;

        string json;
        try
        {
            json = File.ReadAllText(open.FileName, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, Strings.Get("Msg_ImportReadErrorBody", ex.Message),
                Strings.Get("Transfer_ErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!TransferService.TryParse(json, out _, out var parseError))
        {
            MessageBox.Show(this, TransferService.GetErrorMessage(parseError),
                Strings.Get("Transfer_ErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var policyDialog = new ImportOptionsDialog();
        if (policyDialog.ShowDialog(this) != DialogResult.OK) return;
        if (policyDialog.SelectedPolicy == ImportCollisionPolicy.Replace &&
            MessageBox.Show(this, Strings.Get("MsgBox_ImportReplaceBody"),
                Strings.Get("MsgBox_ImportReplaceTitle"), MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        // İçe aktarma düzenleyiciyi yeniden yüklediği için kaydedilmemiş düzenlemeyi korumaya çalış.
        if (!ConfirmDiscardEditorChanges()) return;

        var result = TransferService.ImportJson(_store, _config, json,
            new ImportOptions { CollisionPolicy = policyDialog.SelectedPolicy });
        if (!result.Success)
        {
            MessageBox.Show(this,
                string.IsNullOrWhiteSpace(result.ErrorMessage)
                    ? TransferService.GetErrorMessage(result.ErrorCode)
                    : result.ErrorMessage,
                Strings.Get("Transfer_ErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        bool languageChanged = false;
        if (result.Summary.GlobalSettingsApplied)
        {
            string code = Strings.NormalizeLanguageCode(_config.Language);
            languageChanged = !string.Equals(code, Strings.CurrentLanguageCode, StringComparison.Ordinal);
            if (languageChanged)
            {
                Strings.ApplyLanguage(code);
                LocalizeDefaultTexts();
            }
            // Dil artık kaydedilmiş sayılır; İptal eski dile dönmesin.
            _initialLanguageCode = code;
        }

        LoadValues();
        RefreshFilterBar();
        _editingReminder = null;
        RefreshReminderList(Guid.Empty);
        if (_visibleReminders.Count > 0)
        {
            SelectReminderInList(0);
            LoadReminderIntoEditor(_visibleReminders[0]);
        }
        else
        {
            ClearReminderSelection();
            LoadReminderIntoEditor(null);
        }
        RemindersApplied?.Invoke();
        if (result.Summary.GlobalSettingsApplied) GlobalSettingsImported?.Invoke();
        RefreshPreview();

        var s = result.Summary;
        string summary = Strings.Get("Msg_ImportSuccessBody",
            s.RemindersAdded + s.RemindersUpdated + s.RemindersReplaced,
            s.PresetsAdded + s.PresetsUpdated + s.PresetsReplaced,
            s.TagsAdded + s.TagsUpdated + s.TagsReplaced);
        if (s.GlobalSettingsApplied)
            summary += Environment.NewLine + Strings.Get("Msg_ImportGlobalApplied");
        MessageBox.Show(this, summary, Strings.Get("Msg_ImportSuccessTitle"),
            MessageBoxButtons.OK, MessageBoxIcon.Information);

        // Tıklanan düğme de yeniden kurulacağı için olay bittikten sonra çalıştırılır.
        if (languageChanged) BeginInvoke(new Action(RebuildUiForLanguage));
    }

    private sealed class ExportOptionsDialog : Form
    {
        public ExportRequest? ResultRequest { get; private set; }

        public ExportOptionsDialog(SettingsForm host, List<Guid>? selectedReminderIds)
        {
            Text = Strings.Get("Dialog_ExportTitle");
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            ClientSize = new Size(480, 430);

            int y = 16;
            var scopeTitle = new Label
            {
                Text = Strings.Get("Group_ExportScope"),
                Location = new Point(16, y),
                Size = new Size(448, 22),
                ForeColor = AccentColor,
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            };
            Controls.Add(scopeTitle);
            y += 30;

            var chkReminders = new CheckBox { Text = Strings.Get("Check_ExportReminders"), Location = new Point(24, y), Size = new Size(430, 24), Checked = true, ForeColor = InkColor };
            y += 28;
            var chkPresets = new CheckBox { Text = Strings.Get("Check_ExportPresets"), Location = new Point(24, y), Size = new Size(430, 24), ForeColor = InkColor };
            y += 28;
            var chkTags = new CheckBox { Text = Strings.Get("Check_ExportTags"), Location = new Point(24, y), Size = new Size(430, 24), Checked = true, ForeColor = InkColor };
            y += 28;
            var chkGlobal = new CheckBox { Text = Strings.Get("Check_ExportGlobal"), Location = new Point(24, y), Size = new Size(430, 24), ForeColor = InkColor };
            y += 36;
            Controls.AddRange(new Control[] { chkReminders, chkPresets, chkTags, chkGlobal });

            var scopeTitle2 = new Label
            {
                Text = Strings.Get("Label_ExportReminderSelection"),
                Location = new Point(16, y),
                Size = new Size(448, 22),
                ForeColor = InkColor,
            };
            Controls.Add(scopeTitle2);
            y += 28;

            var rbAll = new RadioButton { Text = Strings.Get("Scope_AllReminders"), Location = new Point(24, y), Size = new Size(430, 24), ForeColor = InkColor };
            y += 26;
            var rbSelected = new RadioButton
            {
                Text = Strings.Get("Scope_SelectedReminders", selectedReminderIds?.Count ?? 0),
                Location = new Point(24, y),
                Size = new Size(430, 24),
                Enabled = selectedReminderIds != null && selectedReminderIds.Count > 0,
                ForeColor = InkColor,
            };
            y += 26;
            var rbTag = new RadioButton { Text = Strings.Get("Scope_TagReminders"), Location = new Point(24, y), Size = new Size(160, 24), ForeColor = InkColor };
            var cmbTag = new ComboBox
            {
                Location = new Point(186, y - 1),
                Size = new Size(200, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f),
            };
            foreach (var tag in host._store.Tags.Where(t => t != null))
                cmbTag.Items.Add(tag.Name);
            if (cmbTag.Items.Count > 0) cmbTag.SelectedIndex = 0;
            Controls.AddRange(new Control[] { rbAll, rbSelected, rbTag, cmbTag });
            if (selectedReminderIds != null && selectedReminderIds.Count > 0) rbSelected.Checked = true;
            else rbAll.Checked = true;
            cmbTag.Enabled = false;
            rbTag.CheckedChanged += (_, _) => cmbTag.Enabled = rbTag.Checked;
            y += 36;

            var chkDeps = new CheckBox
            {
                Text = Strings.Get("Check_IncludeDependencies"),
                Location = new Point(24, y),
                Size = new Size(440, 24),
                Checked = true,
                ForeColor = InkColor,
            };
            y += 28;
            var hint = new Label
            {
                Text = Strings.Get("Hint_ExportDependencies"),
                Location = new Point(24, y),
                Size = new Size(440, 34),
                ForeColor = MutedColor,
                Font = new Font("Segoe UI", 8.5f),
            };
            Controls.AddRange(new Control[] { chkDeps, hint });
            y += 44;

            var chkShare = new CheckBox
            {
                Text = Strings.Get("Check_ExportShareMode"),
                Location = new Point(24, y),
                Size = new Size(440, 24),
                ForeColor = InkColor,
            };
            Controls.Add(chkShare);
            y += 30;

            var error = new Label
            {
                Location = new Point(16, y),
                Size = new Size(448, 22),
                ForeColor = Color.FromArgb(190, 45, 45),
                Font = new Font("Segoe UI", 8.8f),
            };
            Controls.Add(error);
            y += 26;

            var ok = new Button { Text = Strings.Get("BtnOk"), Location = new Point(284, y), Size = new Size(84, 32), FlatStyle = FlatStyle.System };
            var cancel = new Button { Text = Strings.Get("BtnCancel"), Location = new Point(376, y), Size = new Size(88, 32), FlatStyle = FlatStyle.System, DialogResult = DialogResult.Cancel };
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
            ClientSize = new Size(480, y + 48);

            ok.Click += (_, _) =>
            {
                if (!chkReminders.Checked && !chkPresets.Checked && !chkTags.Checked && !chkGlobal.Checked)
                {
                    error.Text = Strings.Get("Msg_ExportNoScope");
                    return;
                }
                var request = new ExportRequest
                {
                    IncludeReminders = chkReminders.Checked,
                    IncludePresets = chkPresets.Checked,
                    IncludeTags = chkTags.Checked,
                    IncludeGlobalSettings = chkGlobal.Checked,
                    IncludeDependencies = chkDeps.Checked,
                    ShareMode = chkShare.Checked,
                };
                if (chkReminders.Checked)
                {
                    if (rbSelected.Checked && selectedReminderIds != null)
                        request.SelectedReminderIds = selectedReminderIds.ToList();
                    else if (rbTag.Checked)
                    {
                        int index = cmbTag.SelectedIndex;
                        if (index < 0 || index >= host._store.Tags.Count)
                        {
                            error.Text = Strings.Get("Msg_ExportSelectTag");
                            return;
                        }
                        request.TagFilterId = host._store.Tags[index].Id;
                    }
                }
                ResultRequest = request;
                DialogResult = DialogResult.OK;
                Close();
            };
        }
    }

    private sealed class ImportOptionsDialog : Form
    {
        private readonly RadioButton _rbMerge;
        private readonly RadioButton _rbCopy;
        private readonly RadioButton _rbReplace;

        public ImportCollisionPolicy SelectedPolicy =>
            _rbMerge.Checked ? ImportCollisionPolicy.Merge :
            _rbReplace.Checked ? ImportCollisionPolicy.Replace :
            ImportCollisionPolicy.NewCopy;

        public ImportOptionsDialog()
        {
            Text = Strings.Get("Dialog_ImportTitle");
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;
            ClientSize = new Size(460, 310);

            var title = new Label
            {
                Text = Strings.Get("Label_ImportCollision"),
                Location = new Point(16, 16),
                Size = new Size(428, 22),
                ForeColor = InkColor,
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            };
            _rbMerge = new RadioButton { Text = Strings.Get("Option_ImportMerge"), Location = new Point(24, 48), Size = new Size(420, 24), ForeColor = InkColor };
            _rbCopy = new RadioButton { Text = Strings.Get("Option_ImportNewCopy"), Location = new Point(24, 78), Size = new Size(420, 24), Checked = true, ForeColor = InkColor };
            _rbReplace = new RadioButton { Text = Strings.Get("Option_ImportReplace"), Location = new Point(24, 108), Size = new Size(420, 24), ForeColor = InkColor };
            var hintMerge = new Label { Text = Strings.Get("Hint_ImportMerge"), Location = new Point(44, 138), Size = new Size(400, 20), ForeColor = MutedColor, Font = new Font("Segoe UI", 8.5f) };
            var hintCopy = new Label { Text = Strings.Get("Hint_ImportNewCopy"), Location = new Point(44, 168), Size = new Size(400, 20), ForeColor = MutedColor, Font = new Font("Segoe UI", 8.5f) };
            var hintReplace = new Label { Text = Strings.Get("Hint_ImportReplace"), Location = new Point(44, 198), Size = new Size(400, 20), ForeColor = MutedColor, Font = new Font("Segoe UI", 8.5f) };
            var ok = new Button { Text = Strings.Get("BtnOk"), Location = new Point(264, 252), Size = new Size(84, 32), FlatStyle = FlatStyle.System };
            var cancel = new Button { Text = Strings.Get("BtnCancel"), Location = new Point(356, 252), Size = new Size(88, 32), FlatStyle = FlatStyle.System, DialogResult = DialogResult.Cancel };
            ok.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
            Controls.AddRange(new Control[] { title, _rbMerge, _rbCopy, _rbReplace, hintMerge, hintCopy, hintReplace, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}
