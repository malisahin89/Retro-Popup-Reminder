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
    // Snooze & actions editor controls
    private CheckBox _chkRemUseGlobalSnooze = null!;
    private ComboBox _cmbRemSnoozeCount = null!;
    private NumericUpDown _numRemSnoozeDur1 = null!, _numRemSnoozeDur2 = null!, _numRemSnoozeMax = null!;
    private TextBox _txtRemSnoozeLabel1 = null!, _txtRemSnoozeLabel2 = null!;
    private ListBox _lstRemActions = null!;
    private RoundedButton _btnRemActionAdd = null!, _btnRemActionEdit = null!, _btnRemActionDelete = null!;
    private RoundedButton _btnRemActionUp = null!, _btnRemActionDown = null!;
    private List<ReminderAction> _remActions = new();
    private bool _extrasLoading;

    // Placeholder helper controls
    private RoundedButton _btnRemInsertPlaceholder = null!;
    private Label _lblRemPlaceholderWarning = null!;
    private TextBox? _lastPlaceholderTarget;

    private TabPage BuildReminderSnoozeActionsTab()
    {
        var page = MakeReminderTabPage("RemTab_SnoozeActions");
        var scroll = MakeTabScrollHost();
        var table = MakePageTable(170);
        int row = 0;

        AddEditorGroupHeader(table, ref row, "Group_RemSnooze");

        _chkRemUseGlobalSnooze = MakeCheck(Strings.Get("Snooze_UseGlobal"));
        _chkRemUseGlobalSnooze.Checked = true;
        _chkRemUseGlobalSnooze.CheckedChanged += (_, _) =>
        {
            if (_extrasLoading || _loadingReminder) return;
            UpdateSnoozeControlsEnabled();
            RefreshPreviewIfReminders();
        };
        AddPageRow(table, row++, string.Empty, _chkRemUseGlobalSnooze, 34);

        _cmbRemSnoozeCount = MakeCombo(new[]
        {
            Strings.Get("Snooze_Count0"),
            Strings.Get("Snooze_Count1"),
            Strings.Get("Snooze_Count2"),
        });
        _cmbRemSnoozeCount.Width = 190;
        _cmbRemSnoozeCount.SelectedIndex = 1;
        _cmbRemSnoozeCount.SelectedIndexChanged += (_, _) =>
        {
            if (_extrasLoading || _loadingReminder) return;
            UpdateSnoozeControlsEnabled();
            RefreshPreviewIfReminders();
        };
        AddPageRow(table, row++, Strings.Get("Label_RemSnoozeButtons"), _cmbRemSnoozeCount, 42);

        _numRemSnoozeDur1 = MakeNumber(0, ReminderSchedule.MaxDelaySeconds, 1, 0);
        _numRemSnoozeDur1.Width = 120;
        _numRemSnoozeDur1.ValueChanged += SnoozeFieldChanged;
        AddPageRow(table, row++, Strings.Get("Label_RemSnoozeDuration1"),
            MakeFlowRow(_numRemSnoozeDur1, MakeDurationHint(_numRemSnoozeDur1)), 42);

        _txtRemSnoozeLabel1 = MakeTextBox();
        _txtRemSnoozeLabel1.TextChanged += SnoozeFieldChanged;
        AddPageRow(table, row++, Strings.Get("Label_RemSnoozeLabel1"), _txtRemSnoozeLabel1, 42);

        _numRemSnoozeDur2 = MakeNumber(0, ReminderSchedule.MaxDelaySeconds, 1, 0);
        _numRemSnoozeDur2.Width = 120;
        _numRemSnoozeDur2.ValueChanged += SnoozeFieldChanged;
        AddPageRow(table, row++, Strings.Get("Label_RemSnoozeDuration2"),
            MakeFlowRow(_numRemSnoozeDur2, MakeDurationHint(_numRemSnoozeDur2)), 42);

        _txtRemSnoozeLabel2 = MakeTextBox();
        _txtRemSnoozeLabel2.TextChanged += SnoozeFieldChanged;
        AddPageRow(table, row++, Strings.Get("Label_RemSnoozeLabel2"), _txtRemSnoozeLabel2, 42);

        _numRemSnoozeMax = MakeNumber(0, 100000, 1, 0);
        _numRemSnoozeMax.Width = 120;
        _numRemSnoozeMax.ValueChanged += SnoozeFieldChanged;
        AddPageRow(table, row++, Strings.Get("Label_RemSnoozeMax"),
            MakeFlowRow(_numRemSnoozeMax, MakeInlineHint(Strings.Get("Snooze_MaxHint"))), 42);

        var reset = MakeSmallButton(Strings.Get("Btn_SnoozeResetGlobal"), 190);
        reset.Click += (_, _) =>
        {
            _extrasLoading = true;
            try
            {
                var defaults = new SnoozeSettings();
                _chkRemUseGlobalSnooze.Checked = true;
                _cmbRemSnoozeCount.SelectedIndex = Math.Clamp(defaults.ButtonCount, 0, 2);
                _numRemSnoozeDur1.Value = Math.Clamp(defaults.DurationSeconds, 0, (int)_numRemSnoozeDur1.Maximum);
                _numRemSnoozeDur2.Value = Math.Clamp(defaults.Duration2Seconds, 0, (int)_numRemSnoozeDur2.Maximum);
                _txtRemSnoozeLabel1.Text = string.Empty;
                _txtRemSnoozeLabel2.Text = string.Empty;
                _numRemSnoozeMax.Value = Math.Clamp(defaults.MaxCount, 0, (int)_numRemSnoozeMax.Maximum);
            }
            finally
            {
                _extrasLoading = false;
            }
            UpdateSnoozeControlsEnabled();
            UpdatePlaceholderWarning();
            RefreshPreviewIfReminders();
        };
        AddPageRow(table, row++, string.Empty, reset, 38);

        AddEditorGroupHeader(table, ref row, "Group_RemActions");

        _lstRemActions = new BufferedListBox
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            IntegralHeight = false,
            Height = 124,
            Font = new Font("Segoe UI", 9f),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
        };
        _lstRemActions.SelectedIndexChanged += (_, _) => UpdateActionButtons();
        _lstRemActions.DoubleClick += (_, _) => EditSelectedAction();
        AddPageRow(table, row++, string.Empty, _lstRemActions, 134);

        _btnRemActionAdd = MakeSmallButton(Strings.Get("Btn_ActionAdd"), 58);
        _btnRemActionEdit = MakeSmallButton(Strings.Get("Btn_ActionEdit"), 58);
        _btnRemActionDelete = MakeSmallButton(Strings.Get("Btn_ActionDelete"), 58);
        _btnRemActionUp = MakeSmallButton(Strings.Get("Btn_ActionUp"), 40);
        _btnRemActionDown = MakeSmallButton(Strings.Get("Btn_ActionDown"), 40);
        _btnRemActionAdd.Click += (_, _) => AddAction();
        _btnRemActionEdit.Click += (_, _) => EditSelectedAction();
        _btnRemActionDelete.Click += (_, _) => DeleteSelectedAction();
        _btnRemActionUp.Click += (_, _) => MoveSelectedAction(-1);
        _btnRemActionDown.Click += (_, _) => MoveSelectedAction(1);
        var actionButtons = MakeFlowRow(_btnRemActionAdd, _btnRemActionEdit, _btnRemActionDelete,
            _btnRemActionUp, _btnRemActionDown);
        AddPageRow(table, row++, string.Empty, actionButtons, 40);

        var hint = new Label
        {
            Text = Strings.Get("Hint_RemActions"),
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.5f),
            AutoSize = false,
        };
        AddPageRow(table, row++, string.Empty, hint, 48);

        scroll.Controls.Add(table);
        page.Controls.Add(scroll);
        return page;
    }

    private static void AddEditorGroupHeader(TableLayoutPanel table, ref int row, string titleKey)
    {
        var label = new Label
        {
            Text = Strings.Get(titleKey),
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ForeColor = AccentColor,
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            TextAlign = ContentAlignment.BottomLeft,
            Margin = new Padding(0, 8, 0, 0),
        };
        AddPageRow(table, row++, string.Empty, label, 34);
    }

    /// <summary>"sn" birimini gösterir ve girilen saniyeyi okunur süreye çevirir (ör. "sn (= 1 sa 30 dk)").</summary>
    private static Label MakeDurationHint(NumericUpDown num)
    {
        var hint = MakeInlineHint(string.Empty);
        void Update(object? s, EventArgs e) => hint.Text = DescribeSeconds((int)num.Value);
        num.ValueChanged += Update;
        Update(null, EventArgs.Empty);
        return hint;
    }

    private static string DescribeSeconds(int seconds)
    {
        string unit = Strings.Get("Snooze_SecondsUnit");
        if (seconds < 60) return unit;
        return $"{unit} (= {PlaceholderEngine.FormatSpan(TimeSpan.FromSeconds(seconds), null)})";
    }

    private static Label MakeInlineHint(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = MutedColor,
        BackColor = Color.White,
        Font = new Font("Segoe UI", 8.8f),
        Margin = new Padding(4, 10, 0, 0),
    };

    private void SnoozeFieldChanged(object? sender, EventArgs e)
    {
        if (_extrasLoading || _loadingReminder) return;
        UpdatePlaceholderWarning();
        RefreshPreviewIfReminders();
    }

    private void UpdateSnoozeControlsEnabled()
    {
        if (_chkRemUseGlobalSnooze == null || _cmbRemSnoozeCount == null) return;
        bool custom = !_chkRemUseGlobalSnooze.Checked;
        int count = _cmbRemSnoozeCount.SelectedIndex;
        _cmbRemSnoozeCount.Enabled = custom;
        _numRemSnoozeDur1.Enabled = custom && count >= 1;
        _txtRemSnoozeLabel1.Enabled = custom && count >= 1;
        _numRemSnoozeDur2.Enabled = custom && count >= 2;
        _txtRemSnoozeLabel2.Enabled = custom && count >= 2;
        _numRemSnoozeMax.Enabled = custom;
    }

    private void SetSnoozeControls(SnoozeSettings settings)
    {
        if (_chkRemUseGlobalSnooze == null) return;
        _extrasLoading = true;
        try
        {
            _chkRemUseGlobalSnooze.Checked = settings.UseGlobal;
            _cmbRemSnoozeCount.SelectedIndex = Math.Clamp(settings.ButtonCount, 0, 2);
            _numRemSnoozeDur1.Value = Math.Clamp(settings.DurationSeconds, 0, (int)_numRemSnoozeDur1.Maximum);
            _numRemSnoozeDur2.Value = Math.Clamp(settings.Duration2Seconds, 0, (int)_numRemSnoozeDur2.Maximum);
            _txtRemSnoozeLabel1.Text = settings.Label ?? string.Empty;
            _txtRemSnoozeLabel2.Text = settings.Label2 ?? string.Empty;
            _numRemSnoozeMax.Value = Math.Clamp(settings.MaxCount, 0, (int)_numRemSnoozeMax.Maximum);
        }
        finally
        {
            _extrasLoading = false;
        }
        UpdateSnoozeControlsEnabled();
    }

    private SnoozeSettings SnapshotSnoozeControls()
    {
        if (_chkRemUseGlobalSnooze == null) return new SnoozeSettings();
        return new SnoozeSettings
        {
            UseGlobal = _chkRemUseGlobalSnooze.Checked,
            ButtonCount = Math.Clamp(_cmbRemSnoozeCount.SelectedIndex, 0, 2),
            DurationSeconds = (int)_numRemSnoozeDur1.Value,
            Duration2Seconds = (int)_numRemSnoozeDur2.Value,
            Label = (_txtRemSnoozeLabel1.Text ?? string.Empty).Trim(),
            Label2 = (_txtRemSnoozeLabel2.Text ?? string.Empty).Trim(),
            MaxCount = (int)_numRemSnoozeMax.Value,
        };
    }

    private bool TryReadSnoozeSettings(out SnoozeSettings settings, out string? error)
    {
        settings = SnapshotSnoozeControls();
        error = null;
        if (settings.UseGlobal) return true;
        if (settings.ButtonCount >= 1 && settings.DurationSeconds <= 0)
        {
            error = Strings.Get("MsgBox_SnoozeInvalidBody");
            return false;
        }
        if (settings.ButtonCount >= 2 && settings.Duration2Seconds <= 0)
        {
            error = Strings.Get("MsgBox_SnoozeInvalidBody");
            return false;
        }
        return true;
    }

    private void LoadExtrasIntoEditor(Reminder? reminder)
    {
        if (_chkRemUseGlobalSnooze == null) return;
        SetSnoozeControls(reminder?.Snooze?.Clone() ?? new SnoozeSettings());

        _remActions.Clear();
        if (reminder?.Actions is { Count: > 0 })
        {
            foreach (var action in reminder.Actions)
                if (action != null) _remActions.Add(action.Clone());
        }
        else
        {
            string label = reminder?.ButtonText ?? _txtRemButton?.Text ?? Strings.Get("DefaultButtonText");
            string url = reminder?.ActionUrl ?? _txtRemAction?.Text ?? string.Empty;
            _remActions.Add(new ReminderAction
            {
                Kind = string.IsNullOrWhiteSpace(url) ? ReminderActionKind.Close : ReminderActionKind.Url,
                Label = label,
                Target = url,
            });
        }

        _remTagIds = reminder?.TagIds?.ToList() ?? new List<Guid>();
        RefreshTagChecklist();
        RefreshActionList(syncLegacy: true);
        UpdatePlaceholderWarning();
    }

    private void RestoreExtrasFromDraft(ReminderEditorDraft draft)
    {
        if (_chkRemUseGlobalSnooze == null) return;
        SetSnoozeControls(draft.Snooze?.Clone() ?? new SnoozeSettings());
        _remActions.Clear();
        if (draft.Actions != null)
            foreach (var action in draft.Actions)
                if (action != null) _remActions.Add(action.Clone());
        _remTagIds = draft.TagIds?.Distinct().ToList() ?? new List<Guid>();
        RefreshTagChecklist();
        RefreshActionList(syncLegacy: false);
        UpdatePlaceholderWarning();
    }

    private List<ReminderAction> CloneEditorActions()
    {
        var list = _remActions.Where(a => a != null).Select(a => a.Clone()).ToList();
        if (list.Count == 0)
        {
            string label = _txtRemButton?.Text ?? Strings.Get("DefaultButtonText");
            string url = (_txtRemAction?.Text ?? string.Empty).Trim();
            list.Add(new ReminderAction
            {
                Kind = url.Length > 0 ? ReminderActionKind.Url : ReminderActionKind.Close,
                Label = label,
                Target = url,
            });
        }
        var first = list[0];
        if (_txtRemButton != null)
            first.Label = _txtRemButton.Text;
        if (first.Kind == ReminderActionKind.Url && _txtRemAction != null)
            first.Target = _txtRemAction.Text;
        return list;
    }

    private string DescribeAction(ReminderAction action)
    {
        string kind = GetActionKindName(action.Kind);
        string label = string.IsNullOrWhiteSpace(action.Label)
            ? Strings.Get("Action_ListNoLabel")
            : action.Label.Trim();
        string target = action.Kind switch
        {
            ReminderActionKind.Url => (action.Target ?? string.Empty).Trim(),
            ReminderActionKind.Program => ((action.Target ?? string.Empty).Trim() +
                                          (string.IsNullOrWhiteSpace(action.Arguments) ? string.Empty : " " + action.Arguments.Trim())),
            ReminderActionKind.FileOrFolder => (action.Target ?? string.Empty).Trim(),
            ReminderActionKind.Snooze => SnoozeService.FormatLabel(Math.Max(1, action.SnoozeSeconds)),
            _ => string.Empty,
        };
        return target.Length > 0 ? $"{label}  -  {kind}  ({target})" : $"{label}  -  {kind}";
    }

    private static string GetActionKindName(ReminderActionKind kind) => kind switch
    {
        ReminderActionKind.Url => Strings.Get("ActionKind_Url"),
        ReminderActionKind.Program => Strings.Get("ActionKind_Program"),
        ReminderActionKind.FileOrFolder => Strings.Get("ActionKind_FileOrFolder"),
        ReminderActionKind.Snooze => Strings.Get("ActionKind_Snooze"),
        ReminderActionKind.CloseAll => Strings.Get("ActionKind_CloseAll"),
        _ => Strings.Get("ActionKind_Close"),
    };

    private void RefreshActionList(bool syncLegacy)
    {
        if (_lstRemActions == null) return;
        int previous = _lstRemActions.SelectedIndex;
        _lstRemActions.BeginUpdate();
        try
        {
            _lstRemActions.Items.Clear();
            foreach (var action in _remActions)
                _lstRemActions.Items.Add(DescribeAction(action));
        }
        finally
        {
            _lstRemActions.EndUpdate();
        }

        bool guard = _loadingReminder;
        _loadingReminder = true;
        try
        {
            if (syncLegacy && _txtRemButton != null && _txtRemAction != null)
            {
                var first = _remActions.Count > 0 ? _remActions[0] : null;
                if (first != null)
                {
                    _txtRemButton.Text = first.Label ?? string.Empty;
                    _txtRemAction.Text = first.Kind == ReminderActionKind.Url ? first.Target ?? string.Empty : string.Empty;
                    _txtRemAction.Enabled = first.Kind == ReminderActionKind.Url;
                }
            }
        }
        finally
        {
            _loadingReminder = guard;
        }

        if (_remActions.Count > 0)
            _lstRemActions.SelectedIndex = Math.Clamp(previous < 0 ? 0 : previous, 0, _remActions.Count - 1);
        UpdateActionButtons();
        UpdatePlaceholderWarning();
        if (syncLegacy) RefreshPreviewIfReminders();
    }

    private void UpdateActionButtons()
    {
        if (_btnRemActionEdit == null) return;
        int index = _lstRemActions.SelectedIndex;
        bool has = index >= 0 && index < _remActions.Count;
        _btnRemActionEdit.Enabled = has;
        _btnRemActionDelete.Enabled = has;
        _btnRemActionUp.Enabled = has && index > 0;
        _btnRemActionDown.Enabled = has && index < _remActions.Count - 1;
    }

    private void AddAction()
    {
        var action = new ReminderAction { Kind = ReminderActionKind.Url };
        if (!ShowActionDialog(action, isNew: true)) return;
        _remActions.Add(action);
        _lstRemActions.SelectedIndex = _remActions.Count - 1;
        RefreshActionList(syncLegacy: _remActions.Count == 1);
        UpdatePlaceholderWarning();
        RefreshPreviewIfReminders();
    }

    private void EditSelectedAction()
    {
        int index = _lstRemActions?.SelectedIndex ?? -1;
        if (index < 0 || index >= _remActions.Count) return;
        var copy = _remActions[index].Clone();
        if (!ShowActionDialog(copy, isNew: false)) return;
        bool first = index == 0;
        _remActions[index] = copy;
        RefreshActionList(syncLegacy: first);
        UpdatePlaceholderWarning();
        RefreshPreviewIfReminders();
    }

    private void DeleteSelectedAction()
    {
        int index = _lstRemActions?.SelectedIndex ?? -1;
        if (index < 0 || index >= _remActions.Count) return;
        _remActions.RemoveAt(index);
        if (_remActions.Count == 0)
        {
            string label = _txtRemButton?.Text ?? Strings.Get("DefaultButtonText");
            string url = _txtRemAction?.Text ?? string.Empty;
            _remActions.Add(new ReminderAction
            {
                Kind = string.IsNullOrWhiteSpace(url) ? ReminderActionKind.Close : ReminderActionKind.Url,
                Label = label,
                Target = url,
            });
        }
        RefreshActionList(syncLegacy: index == 0 || _remActions.Count == 1);
        UpdatePlaceholderWarning();
        RefreshPreviewIfReminders();
    }

    private void MoveSelectedAction(int delta)
    {
        int index = _lstRemActions?.SelectedIndex ?? -1;
        int target = index + delta;
        if (index < 0 || target < 0 || target >= _remActions.Count) return;
        (_remActions[index], _remActions[target]) = (_remActions[target], _remActions[index]);
        _lstRemActions!.SelectedIndex = target;
        RefreshActionList(syncLegacy: index == 0 || target == 0);
        RefreshPreviewIfReminders();
    }

    private bool ShowActionDialog(ReminderAction action, bool isNew)
    {
        using var form = new Form
        {
            Text = Strings.Get(isNew ? "Dialog_ActionNewTitle" : "Dialog_ActionEditTitle"),
            Font = new Font("Segoe UI", 9.5f),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false,
            MaximizeBox = false,
            ShowInTaskbar = false,
            BackColor = Color.White,
            ClientSize = new Size(480, 494),
        };

        int y = 14;
        Label Caption(string key)
        {
            var label = new Label
            {
                Text = Strings.Get(key),
                Location = new Point(16, y + 3),
                Size = new Size(140, 20),
                ForeColor = InkColor,
            };
            form.Controls.Add(label);
            return label;
        }

        ComboBox ControlCombo(string[] items)
        {
            var combo = new ComboBox
            {
                Location = new Point(162, y),
                Size = new Size(302, 26),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f),
            };
            combo.Items.AddRange(items);
            form.Controls.Add(combo);
            y += 36;
            return combo;
        }

        TextBox ControlText()
        {
            var box = new TextBox
            {
                Location = new Point(162, y),
                Size = new Size(302, 26),
                Font = new Font("Segoe UI", 9.5f),
            };
            form.Controls.Add(box);
            y += 36;
            return box;
        }

        Caption("Label_ActionKind");
        var cmbKind = ControlCombo(new[]
        {
            Strings.Get("ActionKind_Url"),
            Strings.Get("ActionKind_Program"),
            Strings.Get("ActionKind_FileOrFolder"),
            Strings.Get("ActionKind_Close"),
            Strings.Get("ActionKind_Snooze"),
            Strings.Get("ActionKind_CloseAll"),
        });
        cmbKind.SelectedIndex = Math.Clamp((int)action.Kind, 0, cmbKind.Items.Count - 1);

        Caption("Label_ActionLabel");
        var txtLabel = ControlText();
        txtLabel.Text = action.Label ?? string.Empty;

        var lblTarget = Caption("Label_ActionTarget");
        var txtTarget = ControlText();
        txtTarget.Text = action.Target ?? string.Empty;

        Caption("Label_ActionArgs");
        var txtArgs = ControlText();
        txtArgs.Text = action.Arguments ?? string.Empty;

        Caption("Label_ActionSnoozeSeconds");
        var numSeconds = new NumericUpDown
        {
            Location = new Point(162, y),
            Size = new Size(140, 26),
            Minimum = 1,
            Maximum = ReminderSchedule.MaxDelaySeconds,
            Value = Math.Clamp(action.SnoozeSeconds <= 0 ? 300 : action.SnoozeSeconds, 1, ReminderSchedule.MaxDelaySeconds),
            Font = new Font("Segoe UI", 9.5f),
        };
        form.Controls.Add(numSeconds);
        var secondsHint = new Label
        {
            Location = new Point(310, y + 4), AutoSize = true, ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.8f), BackColor = Color.White,
        };
        void UpdateSecondsHint(object? s, EventArgs e) => secondsHint.Text = DescribeSeconds((int)numSeconds.Value);
        numSeconds.ValueChanged += UpdateSecondsHint;
        UpdateSecondsHint(null, EventArgs.Empty);
        form.Controls.Add(secondsHint);
        y += 36;

        Caption("Label_ActionAccent");
        var accentRow = new Panel { Location = new Point(162, y), Size = new Size(302, 28) };
        var txtAccent = new TextBox { Location = new Point(0, 1), Size = new Size(228, 26), Font = new Font("Segoe UI", 9.5f) };
        txtAccent.Text = action.AccentColor ?? string.Empty;
        var pickAccent = new Button { Text = Strings.Get("Btn_PickColor"), Location = new Point(234, 0), Size = new Size(68, 27), FlatStyle = FlatStyle.System };
        pickAccent.Click += (_, _) =>
        {
            using var dlg = new ColorDialog { FullOpen = true, AnyColor = true, Color = Rendering.PopupRenderer.ParseColor(txtAccent.Text, AccentColor) };
            if (dlg.ShowDialog(form) == DialogResult.OK)
                txtAccent.Text = $"#{dlg.Color.R:X2}{dlg.Color.G:X2}{dlg.Color.B:X2}";
        };
        accentRow.Controls.Add(txtAccent);
        accentRow.Controls.Add(pickAccent);
        form.Controls.Add(accentRow);
        y += 36;

        Caption("Label_ActionIcon");
        var cmbIcon = new ComboBox
        {
            Location = new Point(162, y),
            Size = new Size(302, 26),
            DropDownStyle = ComboBoxStyle.DropDown,
            Font = new Font("Segoe UI", 9.5f),
        };
        cmbIcon.Items.AddRange(new object[] { "", "link", "play", "folder", "file", "clock", "close", "closeall", "star", "tag", "bell" });
        cmbIcon.Text = action.Icon ?? string.Empty;
        form.Controls.Add(cmbIcon);
        y += 34;

        var hint = new Label
        {
            Location = new Point(16, y),
            Size = new Size(448, 36),
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.5f),
            Text = string.Empty,
        };
        form.Controls.Add(hint);
        y += 40;

        var error = new Label
        {
            Location = new Point(16, y),
            Size = new Size(448, 24),
            ForeColor = Color.FromArgb(190, 45, 45),
            Font = new Font("Segoe UI", 8.8f),
            Text = string.Empty,
        };
        form.Controls.Add(error);

        var ok = new Button
        {
            Text = Strings.Get("BtnOk"),
            Location = new Point(284, 448),
            Size = new Size(84, 32),
            FlatStyle = FlatStyle.System,
        };
        var cancel = new Button
        {
            Text = Strings.Get("BtnCancel"),
            Location = new Point(376, 448),
            Size = new Size(88, 32),
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.Cancel,
        };
        form.Controls.Add(ok);
        form.Controls.Add(cancel);
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        void UpdateKindUi()
        {
            var kind = (ReminderActionKind)Math.Max(0, cmbKind.SelectedIndex);
            bool needsTarget = kind is ReminderActionKind.Url or ReminderActionKind.Program or ReminderActionKind.FileOrFolder;
            bool needsArgs = kind == ReminderActionKind.Program;
            bool needsSnooze = kind == ReminderActionKind.Snooze;
            lblTarget.Text = kind switch
            {
                ReminderActionKind.Url => Strings.Get("Label_ActionUrl"),
                ReminderActionKind.Program => Strings.Get("Label_ActionProgram"),
                ReminderActionKind.FileOrFolder => Strings.Get("Label_ActionFileOrFolder"),
                _ => Strings.Get("Label_ActionTarget"),
            };
            txtTarget.Enabled = needsTarget;
            txtArgs.Enabled = needsArgs;
            numSeconds.Enabled = needsSnooze;
            hint.Text = kind switch
            {
                ReminderActionKind.Url => Strings.Get("Hint_ActionUrl"),
                ReminderActionKind.Program => Strings.Get("Hint_ActionProgram"),
                ReminderActionKind.FileOrFolder => Strings.Get("Hint_ActionFileOrFolder"),
                ReminderActionKind.Snooze => Strings.Get("Hint_ActionSnooze"),
                ReminderActionKind.CloseAll => Strings.Get("Hint_ActionCloseAll"),
                _ => Strings.Get("Hint_ActionClose"),
            };
        }

        cmbKind.SelectedIndexChanged += (_, _) => { error.Text = string.Empty; UpdateKindUi(); };
        UpdateKindUi();

        ok.Click += (_, _) =>
        {
            var kind = (ReminderActionKind)Math.Max(0, cmbKind.SelectedIndex);
            string target = txtTarget.Text.Trim();
            if (kind is ReminderActionKind.Url or ReminderActionKind.Program or ReminderActionKind.FileOrFolder &&
                target.Length == 0)
            {
                error.Text = Strings.Get("MsgBox_ActionTargetRequired");
                return;
            }
            string accent = txtAccent.Text.Trim();
            if (accent.Length > 0 && !IsValidHexColor(accent))
            {
                error.Text = Strings.Get("MsgBox_ActionAccentInvalid");
                return;
            }
            action.Kind = kind;
            action.Label = txtLabel.Text.Trim();
            action.Target = target;
            action.Arguments = txtArgs.Text.Trim();
            action.AccentColor = accent;
            action.Icon = (cmbIcon.Text ?? string.Empty).Trim();
            action.SnoozeSeconds = (int)numSeconds.Value;
            form.DialogResult = DialogResult.OK;
            form.Close();
        };

        return form.ShowDialog(this) == DialogResult.OK;
    }

    private static bool IsValidHexColor(string value)
    {
        string hex = value.Trim().TrimStart('#');
        return (hex.Length == 6 || hex.Length == 8) && hex.All(Uri.IsHexDigit);
    }

    // ===== PLACEHOLDER HELPERS =====

    private void HookPlaceholderTarget(TextBox box)
    {
        box.GotFocus += (_, _) => _lastPlaceholderTarget = box;
    }

    private void ShowPlaceholderMenu()
    {
        var menu = new ContextMenuStrip();
        void AddItem(string key, string token)
        {
            var item = new ToolStripMenuItem($"{Strings.Get(key)}  ({token})");
            item.Click += (_, _) => InsertPlaceholderToken(token);
            menu.Items.Add(item);
        }

        AddItem("Ph_Date", "{date:short}");
        AddItem("Ph_DateLong", "{date:long}");
        AddItem("Ph_Time", "{time}");
        AddItem("Ph_TimeSeconds", "{time:seconds}");
        AddItem("Ph_DateTime", "{datetime}");
        menu.Items.Add(new ToolStripSeparator());
        AddItem("Ph_Countdown", "{countdown}");
        AddItem("Ph_Elapsed", "{elapsed}");
        AddItem("Ph_TriggerCount", "{triggerCount}");
        AddItem("Ph_SnoozeCount", "{snoozeCount}");
        menu.Items.Add(new ToolStripSeparator());
        AddItem("Ph_Title", "{title}");
        AddItem("Ph_Name", "{name}");
        AddItem("Ph_Tags", "{tags}");
        AddItem("Ph_Random", "{random:A|B}");

        menu.Show(_btnRemInsertPlaceholder, new Point(0, _btnRemInsertPlaceholder.Height));
    }

    private void InsertPlaceholderToken(string token)
    {
        TextBox target = _lastPlaceholderTarget != null && !_lastPlaceholderTarget.IsDisposed
            ? _lastPlaceholderTarget
            : _txtRemMessage;
        if (target == null) return;
        int start = Math.Clamp(target.SelectionStart, 0, target.TextLength);
        int length = Math.Clamp(target.SelectionLength, 0, target.TextLength - start);
        string text = target.Text;
        target.Text = text.Substring(0, start) + token + text.Substring(start + length);
        target.SelectionStart = start + token.Length;
        target.SelectionLength = 0;
        target.Focus();
    }

    private void UpdatePlaceholderWarning()
    {
        if (_lblRemPlaceholderWarning == null) return;
        var unknown = new List<string>();
        void Scan(string? text)
        {
            foreach (string key in PlaceholderEngine.FindUnknownKeys(text))
            {
                string token = "{" + key + "}";
                if (!unknown.Contains(token, StringComparer.OrdinalIgnoreCase)) unknown.Add(token);
            }
        }

        Scan(_txtRemTitle?.Text);
        Scan(_txtRemName?.Text);
        Scan(_txtRemMessage?.Text);
        Scan(_txtRemButton?.Text);
        Scan(_txtRemSnoozeLabel1?.Text);
        Scan(_txtRemSnoozeLabel2?.Text);
        foreach (var action in _remActions)
        {
            Scan(action.Label);
            Scan(action.Target);
            Scan(action.Arguments);
        }

        bool any = unknown.Count > 0;
        _lblRemPlaceholderWarning.Visible = true;
        _lblRemPlaceholderWarning.Text = any
            ? Strings.Get("Hint_UnknownPlaceholder", string.Join(", ", unknown))
            : string.Empty;
    }
}
