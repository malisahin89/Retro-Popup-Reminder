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
    // Filtre / gruplama / toplu işlem durumu
    private readonly List<Reminder> _visibleReminders = new();
    private readonly Dictionary<Guid, Tag?> _reminderGroupHeaders = new();
    private readonly HashSet<Guid> _pendingTagFilter = new();
    private bool _filterUntagged;
    private bool _groupByTag;
    private bool _filterLoading;
    private FlowLayoutPanel _tagFilterBar = null!;
    private CheckBox _chkGroupByTag = null!;
    private RoundedButton _btnImport = null!, _btnExport = null!;
    private RoundedButton _btnBulkPause = null!, _btnBulkResume = null!, _btnBulkDelete = null!;
    private RoundedButton _btnBulkAppearance = null!, _btnBulkSnooze = null!, _btnBulkExport = null!;

    /// <summary>
    /// Filtre değişince listeyi yeniler ama düzenleyicideki hatırlatıcıyla liste vurgusunun
    /// ayrışmasını önler: düzenlenen kayıt görünürse seçili kalır, görünmüyorsa seçim kaldırılır.
    /// </summary>
    private void RefreshListForFilterChange()
    {
        RefreshReminderList(_editingReminder?.Id);
        int index = _editingReminder == null ? -1 : _visibleReminders.IndexOf(_editingReminder);
        if (index < 0) ClearReminderSelection();
    }

    private FlowLayoutPanel BuildFilterBar()
    {
        _tagFilterBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = true,
            BackColor = Color.White,
            Margin = new Padding(0, 0, 0, 6),
            Padding = new Padding(0, 2, 0, 2),
        };
        RefreshFilterBar();
        return _tagFilterBar;
    }

    private void RefreshFilterBar()
    {
        if (_tagFilterBar == null || _tagFilterBar.IsDisposed) return;
        bool previous = _filterLoading;
        _filterLoading = true;
        try
        {
            var validTags = new HashSet<Guid>(_store.Tags.Where(t => t != null).Select(t => t.Id));
            _pendingTagFilter.RemoveWhere(id => !validTags.Contains(id));

            _tagFilterBar.SuspendLayout();
            _tagFilterBar.Controls.Clear();

            var clear = MakeSmallButton(Strings.Get("Filter_All"), 62);
            clear.Margin = new Padding(0, 2, 6, 2);
            clear.Click += (_, _) =>
            {
                if (_pendingTagFilter.Count == 0 && !_filterUntagged) return;
                _pendingTagFilter.Clear();
                _filterUntagged = false;
                RefreshFilterBar();
                RefreshListForFilterChange();
            };
            _tagFilterBar.Controls.Add(clear);

            foreach (var tag in _store.Tags.Where(t => t != null))
            {
                var tagCopy = tag;
                var check = new CheckBox
                {
                    Text = (string.IsNullOrWhiteSpace(tagCopy.Icon) ? string.Empty : tagCopy.Icon.Trim() + " ") + tagCopy.Name,
                    AutoSize = true,
                    Checked = _pendingTagFilter.Contains(tagCopy.Id),
                    ForeColor = InkColor,
                    BackColor = Color.White,
                    Font = new Font("Segoe UI", 8.8f),
                    Margin = new Padding(0, 5, 10, 0),
                };
                check.CheckedChanged += (_, _) =>
                {
                    if (_filterLoading) return;
                    if (check.Checked) _pendingTagFilter.Add(tagCopy.Id);
                    else _pendingTagFilter.Remove(tagCopy.Id);
                    RefreshListForFilterChange();
                };
                _tagFilterBar.Controls.Add(check);
            }

            var untagged = new CheckBox
            {
                Text = Strings.Get("Filter_Untagged"),
                AutoSize = true,
                Checked = _filterUntagged,
                ForeColor = InkColor,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 8.8f),
                Margin = new Padding(0, 5, 10, 0),
            };
            untagged.CheckedChanged += (_, _) =>
            {
                if (_filterLoading) return;
                _filterUntagged = untagged.Checked;
                RefreshListForFilterChange();
            };
            _tagFilterBar.Controls.Add(untagged);

            _chkGroupByTag = new CheckBox
            {
                Text = Strings.Get("Filter_GroupByTag"),
                AutoSize = true,
                Checked = _groupByTag,
                ForeColor = InkColor,
                BackColor = Color.White,
                Font = new Font("Segoe UI", 8.8f),
                Margin = new Padding(6, 5, 10, 0),
            };
            _chkGroupByTag.CheckedChanged += (_, _) =>
            {
                if (_filterLoading) return;
                _groupByTag = _chkGroupByTag.Checked;
                RefreshListForFilterChange();
            };
            _tagFilterBar.Controls.Add(_chkGroupByTag);

            _btnImport = MakeSmallButton(Strings.Get("Btn_Import"), 74);
            _btnImport.Margin = new Padding(6, 1, 6, 1);
            _btnImport.Click += (_, _) => ImportFromFile();
            _tagFilterBar.Controls.Add(_btnImport);

            _btnExport = MakeSmallButton(Strings.Get("Btn_Export"), 74);
            _btnExport.Margin = new Padding(0, 1, 0, 1);
            _btnExport.Click += (_, _) => ExportToFile();
            _tagFilterBar.Controls.Add(_btnExport);
        }
        finally
        {
            _filterLoading = previous;
            _tagFilterBar.ResumeLayout(true);
        }
    }

    private FlowLayoutPanel BuildBulkBar()
    {
        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };

        _btnBulkPause = MakeSmallButton(Strings.Get("Btn_BulkPause"), 80);
        _btnBulkResume = MakeSmallButton(Strings.Get("Btn_BulkResume"), 80);
        _btnBulkDelete = MakeSmallButton(Strings.Get("Btn_BulkDelete"), 62);
        _btnBulkAppearance = MakeSmallButton(Strings.Get("Btn_BulkAppearance"), 112);
        _btnBulkSnooze = MakeSmallButton(Strings.Get("Btn_BulkSnooze"), 100);
        _btnBulkExport = MakeSmallButton(Strings.Get("Btn_BulkExport"), 88);

        _btnBulkPause.Click += (_, _) => BulkSetEnabled(false);
        _btnBulkResume.Click += (_, _) => BulkSetEnabled(true);
        _btnBulkDelete.Click += (_, _) => BulkDeleteSelected();
        _btnBulkAppearance.Click += (_, _) => BulkApplyAppearance();
        _btnBulkSnooze.Click += (_, _) => BulkApplySnooze();
        _btnBulkExport.Click += (_, _) => ExportToFile(GetSelectedReminders().Select(r => r.Id).ToList());

        foreach (var button in new[]
                 {
                     _btnBulkPause, _btnBulkResume, _btnBulkDelete,
                     _btnBulkAppearance, _btnBulkSnooze, _btnBulkExport,
                 })
        {
            button.Height = 30;
            button.Margin = new Padding(0, 4, 6, 0);
            bar.Controls.Add(button);
        }
        return bar;
    }

    private List<Reminder> BuildFilteredReminders()
    {
        _reminderGroupHeaders.Clear();
        var filtered = TagService.Filter(_store, _pendingTagFilter, _filterUntagged);
        if (!_groupByTag) return filtered;

        var tagOrder = new Dictionary<Guid, int>();
        for (int i = 0; i < _store.Tags.Count; i++)
            if (_store.Tags[i] != null) tagOrder[_store.Tags[i].Id] = i;

        var entries = new List<(Reminder Reminder, int GroupIndex, Tag? GroupTag)>();
        foreach (var reminder in filtered)
        {
            Tag? firstTag = null;
            int group = int.MaxValue;
            if (reminder.TagIds != null)
            {
                foreach (Guid id in reminder.TagIds)
                {
                    if (tagOrder.TryGetValue(id, out int order) && order < group)
                    {
                        group = order;
                        firstTag = _store.Tags[order];
                    }
                }
            }
            entries.Add((reminder, group, firstTag));
        }

        var ordered = entries
            .OrderBy(e => e.GroupIndex)
            .Select(e => e.Reminder)
            .ToList();

        Tag? previousGroup = null;
        bool first = true;
        foreach (var entry in entries.OrderBy(e => e.GroupIndex))
        {
            if (first || !ReferenceEquals(entry.GroupTag, previousGroup))
            {
                _reminderGroupHeaders[entry.Reminder.Id] = entry.GroupTag;
                previousGroup = entry.GroupTag;
                first = false;
            }
        }
        return ordered;
    }

    private Reminder? GetReminderAtListIndex(int index) =>
        index >= 0 && index < _visibleReminders.Count ? _visibleReminders[index] : null;

    private List<Reminder> GetSelectedReminders()
    {
        var result = new List<Reminder>();
        foreach (int index in _lstReminders.SelectedIndices)
        {
            var reminder = GetReminderAtListIndex(index);
            if (reminder != null && !result.Contains(reminder)) result.Add(reminder);
        }
        if (result.Count == 0)
        {
            var single = GetReminderAtListIndex(_lstReminders.SelectedIndex);
            if (single != null) result.Add(single);
        }
        return result;
    }

    /// <summary>
    /// Toplu işlem düzenleyiciyi yeniden yükleyecekse kaydedilmemiş değişiklikleri sorar.
    /// Seçim önceden alınmış olmalı: "Evet" listeyi yenileyip seçimi değiştirir.
    /// </summary>
    private bool ConfirmBulkOverEditor(List<Reminder> selected) =>
        _editingReminder == null || !selected.Contains(_editingReminder) || ConfirmDiscardEditorChanges();

    private void BulkSetEnabled(bool enabled)
    {
        var selected = GetSelectedReminders();
        if (selected.Count == 0) return;
        if (!ConfirmBulkOverEditor(selected)) return;
        var now = DateTime.Now;
        foreach (var reminder in selected)
        {
            if (!enabled) { reminder.Enabled = false; continue; }
            if (reminder.Enabled) continue;
            reminder.Enabled = true;
            ReminderRuntimeState.ResetForReenable(reminder, now);
        }
        RemindersApplied?.Invoke();
        RefreshReminderList(selected[0].Id);
        if (_editingReminder != null && selected.Contains(_editingReminder))
            LoadReminderIntoEditor(_editingReminder);
        RefreshPreviewIfReminders();
    }

    private void BulkDeleteSelected()
    {
        var selected = GetSelectedReminders();
        if (selected.Count == 0) return;
        // Silme, seçimden bağımsız olarak düzenleyiciyi her zaman yeniden yükler.
        if (!ConfirmDiscardEditorChanges()) return;
        if (MessageBox.Show(this, Strings.Get("MsgBox_BulkDeleteBody", selected.Count),
                Strings.Get("MsgBox_BulkDeleteTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            != DialogResult.Yes) return;

        var removeIds = new HashSet<Guid>(selected.Select(r => r.Id));
        _store.Reminders.RemoveAll(r => removeIds.Contains(r.Id));
        foreach (var reminder in _store.Reminders)
        {
            if (reminder.Sources != null) reminder.Sources.RemoveAll(removeIds.Contains);
            if (reminder.SatisfiedSources != null)
                foreach (Guid id in removeIds) reminder.SatisfiedSources.Remove(id);
            reminder.PendingTriggers?.RemoveAll(p => p.SourceId.HasValue && removeIds.Contains(p.SourceId.Value));
            if (reminder.Kind == ScheduleKind.Chained && (reminder.Sources == null || reminder.Sources.Count == 0))
            {
                reminder.Enabled = false;
                reminder.PendingTriggers?.Clear();
            }
        }
        RemindersApplied?.Invoke();
        RefreshFilterBar();
        RefreshReminderList(Guid.Empty);
        _editingReminder = null;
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
        RefreshPreviewIfReminders();
    }

    private void BulkApplyAppearance()
    {
        var selected = GetSelectedReminders();
        if (selected.Count == 0)
        {
            MessageBox.Show(this, Strings.Get("MsgBox_SelectReminderBody"),
                Strings.Get("MsgBox_SelectReminderTitle"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!ConfirmBulkOverEditor(selected)) return;

        using var dialog = new Form
        {
            Text = Strings.Get("Dialog_BulkAppearanceTitle"),
            Font = new Font("Segoe UI", 9.5f),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Color.White,
            ClientSize = new Size(420, 170),
        };
        var label = new Label
        {
            Text = Strings.Get("Label_BulkAppearanceTarget"),
            Location = new Point(16, 20),
            Size = new Size(120, 22),
            ForeColor = InkColor,
        };
        var combo = new ComboBox
        {
            Location = new Point(140, 16),
            Size = new Size(256, 26),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f),
        };
        combo.Items.Add(Strings.Get("AppearanceBase_Global"));
        foreach (var preset in _store.Presets.Where(p => p != null))
            combo.Items.Add(preset.Name);
        combo.SelectedIndex = 0;

        var hint = new Label
        {
            Text = Strings.Get("Hint_BulkAppearance"),
            Location = new Point(16, 58),
            Size = new Size(384, 38),
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.5f),
        };
        var ok = new Button { Text = Strings.Get("BtnOk"), Location = new Point(212, 122), Size = new Size(84, 32), FlatStyle = FlatStyle.System };
        var cancel = new Button { Text = Strings.Get("BtnCancel"), Location = new Point(308, 122), Size = new Size(88, 32), FlatStyle = FlatStyle.System, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => { dialog.DialogResult = DialogResult.OK; dialog.Close(); };
        dialog.Controls.AddRange(new Control[] { label, combo, hint, ok, cancel });
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        Guid? presetId = null;
        if (combo.SelectedIndex > 0 && combo.SelectedIndex - 1 < _store.Presets.Count)
            presetId = _store.Presets[combo.SelectedIndex - 1]?.Id;
        foreach (var reminder in selected)
            TagService.ApplyAppearance(reminder, presetId, null, false);

        RemindersApplied?.Invoke();
        RefreshReminderList(selected[0].Id);
        if (_editingReminder != null && selected.Contains(_editingReminder))
            LoadReminderIntoEditor(_editingReminder);
        RefreshPreviewIfReminders();
    }

    private void BulkApplySnooze()
    {
        var selected = GetSelectedReminders();
        if (selected.Count == 0)
        {
            MessageBox.Show(this, Strings.Get("MsgBox_SelectReminderBody"),
                Strings.Get("MsgBox_SelectReminderTitle"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!ConfirmBulkOverEditor(selected)) return;

        using var dialog = new Form
        {
            Text = Strings.Get("Dialog_BulkSnoozeTitle"),
            Font = new Font("Segoe UI", 9.5f),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Color.White,
            ClientSize = new Size(440, 300),
        };
        int y = 16;
        Label Caption(string text)
        {
            var l = new Label { Text = text, Location = new Point(16, y + 4), Size = new Size(170, 22), ForeColor = InkColor };
            dialog.Controls.Add(l);
            return l;
        }
        var useGlobal = new CheckBox
        {
            Text = Strings.Get("Snooze_UseGlobal"),
            Location = new Point(190, y),
            Size = new Size(230, 24),
            Checked = true,
            ForeColor = InkColor,
        };
        dialog.Controls.Add(useGlobal);
        y += 36;

        Caption(Strings.Get("Label_RemSnoozeButtons"));
        var cmbCount = new ComboBox { Location = new Point(190, y), Size = new Size(150, 26), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.5f) };
        cmbCount.Items.AddRange(new object[] { Strings.Get("Snooze_Count0"), Strings.Get("Snooze_Count1"), Strings.Get("Snooze_Count2") });
        cmbCount.SelectedIndex = 1;
        dialog.Controls.Add(cmbCount);
        y += 36;

        Caption(Strings.Get("Label_RemSnoozeDuration1"));
        var num1 = new NumericUpDown { Location = new Point(190, y), Size = new Size(150, 26), Minimum = 0, Maximum = ReminderSchedule.MaxDelaySeconds, Value = 300, Font = new Font("Segoe UI", 9.5f) };
        dialog.Controls.Add(num1);
        y += 36;

        Caption(Strings.Get("Label_RemSnoozeDuration2"));
        var num2 = new NumericUpDown { Location = new Point(190, y), Size = new Size(150, 26), Minimum = 0, Maximum = ReminderSchedule.MaxDelaySeconds, Value = 3600, Font = new Font("Segoe UI", 9.5f) };
        dialog.Controls.Add(num2);
        y += 36;

        Caption(Strings.Get("Label_RemSnoozeMax"));
        var numMax = new NumericUpDown { Location = new Point(190, y), Size = new Size(150, 26), Minimum = 0, Maximum = 100000, Value = 0, Font = new Font("Segoe UI", 9.5f) };
        dialog.Controls.Add(numMax);
        y += 44;

        var error = new Label { Location = new Point(16, y), Size = new Size(408, 22), ForeColor = Color.FromArgb(190, 45, 45), Font = new Font("Segoe UI", 8.8f) };
        dialog.Controls.Add(error);
        y += 28;

        var ok = new Button { Text = Strings.Get("BtnOk"), Location = new Point(230, y), Size = new Size(84, 32), FlatStyle = FlatStyle.System };
        var cancel = new Button { Text = Strings.Get("BtnCancel"), Location = new Point(326, y), Size = new Size(88, 32), FlatStyle = FlatStyle.System, DialogResult = DialogResult.Cancel };
        dialog.Controls.Add(ok);
        dialog.Controls.Add(cancel);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        dialog.ClientSize = new Size(440, y + 48);

        void UpdateEnabled()
        {
            bool custom = !useGlobal.Checked;
            cmbCount.Enabled = custom;
            num1.Enabled = custom && cmbCount.SelectedIndex >= 1;
            num2.Enabled = custom && cmbCount.SelectedIndex >= 2;
            numMax.Enabled = custom;
        }
        useGlobal.CheckedChanged += (_, _) => UpdateEnabled();
        cmbCount.SelectedIndexChanged += (_, _) => UpdateEnabled();
        UpdateEnabled();

        ok.Click += (_, _) =>
        {
            if (!useGlobal.Checked)
            {
                if (cmbCount.SelectedIndex >= 1 && num1.Value <= 0 || cmbCount.SelectedIndex >= 2 && num2.Value <= 0)
                {
                    error.Text = Strings.Get("MsgBox_SnoozeInvalidBody");
                    return;
                }
            }
            dialog.DialogResult = DialogResult.OK;
            dialog.Close();
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var settings = new SnoozeSettings
        {
            UseGlobal = useGlobal.Checked,
            ButtonCount = Math.Clamp(cmbCount.SelectedIndex, 0, 2),
            DurationSeconds = (int)num1.Value,
            Duration2Seconds = (int)num2.Value,
            MaxCount = (int)numMax.Value,
        };
        foreach (var reminder in selected)
            TagService.ApplySnoozeSettings(reminder, settings);

        RemindersApplied?.Invoke();
        RefreshReminderList(selected[0].Id);
        if (_editingReminder != null && selected.Contains(_editingReminder))
            LoadReminderIntoEditor(_editingReminder);
        RefreshPreviewIfReminders();
    }

    private void OnStoreMutatedByDialog()
    {
        RemindersApplied?.Invoke();
        RefreshFilterBar();
        RefreshReminderList(_editingReminder?.Id ?? Guid.Empty);
        RefreshPreviewIfReminders();
    }
}
