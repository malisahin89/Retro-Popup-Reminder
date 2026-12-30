using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using RetroPopup.Models;
using RetroPopup.Properties;
using RetroPopup.Services;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    private string? PromptPresetName(IWin32Window? owner, string titleKey, string initial, Guid? excludeId)
    {
        return PresetNameDialog.Show(owner ?? this, Strings.Get(titleKey),
            Strings.Get("PresetNameDialog_Label"), initial,
            name => PresetService.ValidateName(name, excludeId, _store.Presets) switch
            {
                PresetNameError.Empty => Strings.Get("PresetName_ErrorEmpty"),
                PresetNameError.Duplicate => Strings.Get("PresetName_ErrorDuplicate"),
                _ => null,
            });
    }

    private string SuggestPresetName(string? baseName)
    {
        string root = string.IsNullOrWhiteSpace(baseName)
            ? Strings.Get("Preset_DefaultName")
            : baseName.Trim();
        string candidate = root;
        int suffix = 2;
        while (PresetService.ValidateName(candidate, null, _store.Presets) == PresetNameError.Duplicate)
            candidate = $"{root} ({suffix++})";
        return candidate;
    }

    private PopupConfig GetCurrentAppearanceSnapshot()
    {
        CollectValues();
        var effective = ResolveCurrentAppearanceConfig();
        return PopupConfigResolver.CreateAppearanceSnapshot(effective);
    }

    private void ApplyPresetStoreChanges()
    {
        ReminderStoreManager.Normalize(_store);
        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            RefreshReminderList(_editingReminder?.Id);
        }
        finally
        {
            _loadingReminder = previous;
        }
        RemindersApplied?.Invoke();
        RefreshPreviewIfReminders();
    }

    private void SaveCurrentAppearanceAsPreset()
    {
        string? name = PromptPresetName(this, "PresetNameDialog_Title",
            SuggestPresetName(null), null);
        if (name == null) return;

        var snapshot = GetCurrentAppearanceSnapshot();
        var preset = PresetService.CreatePreset(_store, name, snapshot);
        if (preset == null) return;

        _remPresetId = preset.Id;
        _remOverride = null;
        _remUseGlobalColors = false;
        RefreshReminderAppearanceUi();
        ApplyPresetStoreChanges();
        MessageBox.Show(this, Strings.Get("Msg_PresetCreated", preset.Name),
            Strings.Get("PresetNameDialog_Title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        RefreshPreviewIfReminders();
    }

    private bool ConfirmOverwritePreset(IWin32Window owner, ThemePreset preset) =>
        MessageBox.Show(owner, Strings.Get("PresetUpdateFromEditor_Body", preset.Name),
            Strings.Get("PresetUpdateFromEditor_Title"), MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) == DialogResult.Yes;

    private void UpdateSelectedPresetFromEditor()
    {
        var preset = CurrentReminderPreset();
        if (preset == null)
        {
            MessageBox.Show(this, Strings.Get("Msg_PresetSelectFirst"),
                Strings.Get("PresetUpdate_Title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!ConfirmOverwritePreset(this, preset)) return;
        UpdatePresetInteractive(this, preset, null, GetCurrentAppearanceSnapshot());
    }

    private (Guid? PresetId, AppearanceOverride? Override, bool UseGlobalColors) SnapshotAppearance(Reminder reminder) =>
        (reminder.PresetId, reminder.AppearanceOverride?.Clone(), reminder.UseGlobalColorsWithTheme);

    private void RestoreAppearance(Reminder reminder,
        (Guid? PresetId, AppearanceOverride? Override, bool UseGlobalColors) snapshot)
    {
        reminder.PresetId = snapshot.PresetId;
        reminder.AppearanceOverride = snapshot.Override?.Clone();
        reminder.UseGlobalColorsWithTheme = snapshot.UseGlobalColors;
    }

    /// <summary>
    /// Düzenleyicideki henüz kaydedilmemiş görünüm durumunu, etkilenen küme hesabının
    /// doğru yapılması için bellekteki hatırlatıcıya yansıtır. Çağıran gerekirse geri alır.
    /// </summary>
    private void PushEditorAppearanceToEditingReminder()
    {
        if (_editingReminder == null || !_store.Reminders.Contains(_editingReminder)) return;
        _editingReminder.PresetId = _remPresetId;
        _editingReminder.AppearanceOverride =
            _remOverride?.HasLocalOverrides() == true ? _remOverride.Clone() : null;
        _editingReminder.UseGlobalColorsWithTheme = _remUseGlobalColors;
    }

    private void PullEditorAppearanceFromEditingReminder()
    {
        if (_editingReminder == null || !_store.Reminders.Contains(_editingReminder)) return;
        _remPresetId = _editingReminder.PresetId;
        _remOverride = _editingReminder.AppearanceOverride?.Clone();
        _remUseGlobalColors = _editingReminder.UseGlobalColorsWithTheme;
    }

    private static string BuildUserListText(IEnumerable<Reminder> users, int max = 8)
    {
        var names = users
            .Where(r => r != null)
            .Select(r => string.IsNullOrWhiteSpace(r.Title) ? Strings.Get("DrawItem_NoTitle") : r.Title!.Trim())
            .Take(max)
            .ToList();
        string text = string.Join(Environment.NewLine, names.Select(n => "• " + n));
        if (users.Count() > max) text += Environment.NewLine + "…";
        return text;
    }

    private bool UpdatePresetInteractive(IWin32Window? owner, ThemePreset preset, string? newName, PopupConfig newSnapshot)
    {
        if (preset == null) return false;
        if (newName != null &&
            PresetService.ValidateName(newName, preset.Id, _store.Presets) != PresetNameError.None)
            return false;

        var edited = _editingReminder != null && _store.Reminders.Contains(_editingReminder)
            ? _editingReminder
            : null;
        (Guid? PresetId, AppearanceOverride? Override, bool UseGlobalColors)? backup = null;
        if (edited != null)
        {
            backup = SnapshotAppearance(edited);
            PushEditorAppearanceToEditingReminder();
        }

        var (plain, exceptions) = PresetService.SplitUsers(_store, preset.Id);
        PresetUpdatePlainChoice? plainChoice = null;
        PresetUpdateOverrideChoice? overrideChoice = null;

        if (plain.Count > 0)
        {
            int choice = ChoiceDialog.Show(owner ?? this,
                Strings.Get("PresetUpdate_Title"),
                Strings.Get("PresetUpdate_PlainBody", plain.Count),
                Strings.Get("Option_PresetUpdate"),
                Strings.Get("Option_PresetKeepOld"));
            if (choice < 0)
            {
                if (edited != null && backup.HasValue) RestoreAppearance(edited, backup.Value);
                return false;
            }
            plainChoice = (PresetUpdatePlainChoice)choice;
        }

        if (exceptions.Count > 0)
        {
            int choice = ChoiceDialog.Show(owner ?? this,
                Strings.Get("PresetUpdate_OverrideTitle"),
                Strings.Get("PresetUpdate_OverrideBody", exceptions.Count, BuildUserListText(exceptions)),
                Strings.Get("Option_KeepOverrides"),
                Strings.Get("Option_SwitchFull"),
                Strings.Get("Option_DetachOld"));
            if (choice < 0)
            {
                if (edited != null && backup.HasValue) RestoreAppearance(edited, backup.Value);
                return false;
            }
            overrideChoice = (PresetUpdateOverrideChoice)choice;
        }

        bool ok = PresetService.ApplyUpdate(_store, preset.Id, _config, newName, newSnapshot,
            plainChoice, overrideChoice);
        if (!ok)
        {
            if (edited != null && backup.HasValue) RestoreAppearance(edited, backup.Value);
            return false;
        }

        if (edited != null)
            PullEditorAppearanceFromEditingReminder();

        RefreshReminderAppearanceUi();
        ApplyPresetStoreChanges();
        return true;
    }

    private bool DeletePresetInteractive(IWin32Window? owner, ThemePreset preset)
    {
        if (preset == null) return false;

        var edited = _editingReminder != null && _store.Reminders.Contains(_editingReminder)
            ? _editingReminder
            : null;
        (Guid? PresetId, AppearanceOverride? Override, bool UseGlobalColors)? backup = null;
        if (edited != null)
        {
            backup = SnapshotAppearance(edited);
            PushEditorAppearanceToEditingReminder();
        }

        var users = PresetService.GetUsers(_store, preset.Id);
        PresetDeleteChoice? choice = null;
        if (users.Count == 0)
        {
            var answer = MessageBox.Show(owner ?? this,
                Strings.Get("PresetDelete_Confirm", preset.Name),
                Strings.Get("PresetDelete_Title"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                if (edited != null && backup.HasValue) RestoreAppearance(edited, backup.Value);
                return false;
            }
        }
        else
        {
            int result = ChoiceDialog.Show(owner ?? this,
                Strings.Get("PresetDelete_Title"),
                Strings.Get("PresetDelete_UsersBody", users.Count, BuildUserListText(users)),
                Strings.Get("Option_ReturnGlobal"),
                Strings.Get("Option_KeepCopy"));
            if (result < 0)
            {
                if (edited != null && backup.HasValue) RestoreAppearance(edited, backup.Value);
                return false;
            }
            choice = (PresetDeleteChoice)result;
        }

        bool ok = PresetService.DeletePreset(_store, preset.Id, _config, choice);
        if (!ok)
        {
            if (edited != null && backup.HasValue) RestoreAppearance(edited, backup.Value);
            return false;
        }

        if (edited != null)
        {
            PullEditorAppearanceFromEditingReminder();
        }
        else if (_remPresetId == preset.Id)
        {
            if (choice == PresetDeleteChoice.KeepCopy)
            {
                var oldEffective = PopupConfigResolver.ResolveAppearanceFromBase(
                    _config, preset.Config, _remOverride, _remUseGlobalColors);
                _remOverride = AppearanceOverride.FromConfig(oldEffective);
                _remUseGlobalColors = false;
            }
            _remPresetId = null;
        }

        RefreshReminderAppearanceUi();
        ApplyPresetStoreChanges();
        return true;
    }

    private void OpenPresetManager()
    {
        using var dialog = new PresetManagerDialog(this);
        dialog.ShowDialog(this);
        RefreshReminderAppearanceUi();
        RefreshPreviewIfReminders();
    }

    private sealed class PresetManagerDialog : Form
    {
        private readonly SettingsForm _host;
        private readonly ListBox _list;
        private readonly Label _lblEmpty;
        private readonly Button _btnNew, _btnDuplicate, _btnEdit, _btnRename, _btnDelete, _btnClose;
        private readonly List<Guid> _ids = new();

        public PresetManagerDialog(SettingsForm host)
        {
            _host = host;
            Text = Strings.Get("PresetManager_Title");
            Font = new Font("Segoe UI", 9.5f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(520, 420);
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.White;

            var lblList = new Label
            {
                Text = Strings.Get("PresetManager_ListLabel"),
                Location = new Point(16, 14),
                AutoSize = true,
                ForeColor = Color.FromArgb(32, 45, 64),
            };
            _list = new ListBox
            {
                Location = new Point(16, 38),
                Size = new Size(488, 230),
                IntegralHeight = false,
                Font = new Font("Segoe UI", 9.5f),
            };
            _list.SelectedIndexChanged += (_, _) => UpdateButtons();

            _lblEmpty = new Label
            {
                Location = new Point(16, 140),
                Size = new Size(488, 24),
                Text = Strings.Get("PresetManager_Empty"),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(110, 120, 135),
                BackColor = Color.FromArgb(249, 250, 252),
                Visible = false,
            };

            _btnNew = MakeDialogButton(Strings.Get("PresetManager_New"), new Rectangle(16, 282, 150, 32));
            _btnDuplicate = MakeDialogButton(Strings.Get("PresetManager_Duplicate"), new Rectangle(174, 282, 110, 32));
            _btnEdit = MakeDialogButton(Strings.Get("PresetManager_Edit"), new Rectangle(292, 282, 170, 32));
            _btnRename = MakeDialogButton(Strings.Get("PresetManager_Rename"), new Rectangle(16, 324, 150, 32));
            _btnDelete = MakeDialogButton(Strings.Get("PresetManager_Delete"), new Rectangle(174, 324, 110, 32));
            _btnClose = MakeDialogButton(Strings.Get("PresetManager_Close"), new Rectangle(414, 368, 90, 32));
            _btnClose.DialogResult = DialogResult.OK;

            _btnNew.Click += (_, _) => CreateNew();
            _btnDuplicate.Click += (_, _) => DuplicateSelected();
            _btnEdit.Click += (_, _) => UpdateSelected();
            _btnRename.Click += (_, _) => RenameSelected();
            _btnDelete.Click += (_, _) => DeleteSelected();

            Controls.AddRange(new Control[]
            {
                lblList, _lblEmpty, _list, _btnNew, _btnDuplicate, _btnEdit, _btnRename, _btnDelete, _btnClose,
            });
            CancelButton = _btnClose;
            RefreshList(null);
        }

        private static Button MakeDialogButton(string text, Rectangle bounds) => new()
        {
            Text = text,
            Location = bounds.Location,
            Size = bounds.Size,
            FlatStyle = FlatStyle.System,
            Font = new Font("Segoe UI", 9.5f),
        };

        private ThemePreset? SelectedPreset()
        {
            int index = _list.SelectedIndex;
            if (index < 0 || index >= _ids.Count) return null;
            return _host._store.Presets?.FirstOrDefault(p => p != null && p.Id == _ids[index]);
        }

        private void RefreshList(Guid? selectId)
        {
            var presets = _host._store.Presets ?? new List<ThemePreset>();
            _ids.Clear();
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();
                foreach (var preset in presets)
                {
                    if (preset == null) continue;
                    _ids.Add(preset.Id);
                    int users = PresetService.GetUsers(_host._store, preset.Id).Count;
                    string suffix = users > 0
                        ? "  —  " + Strings.Get("PresetManager_UsersSuffix", users)
                        : string.Empty;
                    _list.Items.Add(preset.Name + suffix);
                }
                if (_ids.Count == 0)
                {
                    _list.ClearSelected();
                }
                else
                {
                    int index = selectId.HasValue ? _ids.IndexOf(selectId.Value) : -1;
                    if (index < 0) index = 0;
                    _list.SelectedIndex = index;
                }
            }
            finally
            {
                _list.EndUpdate();
            }
            _lblEmpty.Visible = _ids.Count == 0;
            if (_lblEmpty.Visible) _lblEmpty.BringToFront();
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool hasSelection = SelectedPreset() != null;
            _btnDuplicate.Enabled = hasSelection;
            _btnEdit.Enabled = hasSelection;
            _btnRename.Enabled = hasSelection;
            _btnDelete.Enabled = hasSelection;
        }

        private void CreateNew()
        {
            string initial = _host.SuggestPresetName(null);
            string? name = _host.PromptPresetName(this, "PresetNameDialog_Title", initial, null);
            if (name == null) return;
            var preset = PresetService.CreatePreset(_host._store, name, _host.GetCurrentAppearanceSnapshot());
            if (preset == null) return;
            _host.ApplyPresetStoreChanges();
            _host.RefreshReminderAppearanceUi();
            _host.RefreshPreviewIfReminders();
            RefreshList(preset.Id);
        }

        private void DuplicateSelected()
        {
            var selected = SelectedPreset();
            if (selected == null) return;
            string initial = _host.SuggestPresetName(selected.Name);
            string? name = _host.PromptPresetName(this, "PresetNameDialog_Title", initial, null);
            if (name == null) return;
            var copy = PresetService.CreatePreset(_host._store, name,
                PopupConfigResolver.CreateAppearanceSnapshot(selected.Config));
            if (copy == null) return;
            _host.ApplyPresetStoreChanges();
            _host.RefreshReminderAppearanceUi();
            _host.RefreshPreviewIfReminders();
            RefreshList(copy.Id);
        }

        private void UpdateSelected()
        {
            var selected = SelectedPreset();
            if (selected == null) return;
            if (!_host.ConfirmOverwritePreset(this, selected)) return;
            var snapshot = _host.GetCurrentAppearanceSnapshot();
            if (_host.UpdatePresetInteractive(this, selected, null, snapshot))
            {
                _host.RefreshReminderAppearanceUi();
                RefreshList(selected.Id);
            }
        }

        private void RenameSelected()
        {
            var selected = SelectedPreset();
            if (selected == null) return;
            string? name = _host.PromptPresetName(this, "PresetRenameDialog_Title", selected.Name, selected.Id);
            if (name == null) return;
            selected.Name = name;
            selected.UpdatedAt = DateTime.Now;
            _host.ApplyPresetStoreChanges();
            _host.RefreshReminderAppearanceUi();
            RefreshList(selected.Id);
        }

        private void DeleteSelected()
        {
            var selected = SelectedPreset();
            if (selected == null) return;
            if (_host.DeletePresetInteractive(this, selected))
            {
                _host.RefreshReminderAppearanceUi();
                RefreshList(null);
            }
        }
    }
}
