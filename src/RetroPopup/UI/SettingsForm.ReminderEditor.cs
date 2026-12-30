using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using RetroPopup.Properties;

using RetroPopup.Models;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    // Hatırlatıcı düzenleyici
    private CardPanel _cardReminderEditor = null!;
    private TabControl _remTabs = null!;
    private TableLayoutPanel _remTimingTable = null!;
    private Panel _remTimingPanel = null!;
    private TextBox _txtRemTitle = null!, _txtRemName = null!, _txtRemMessage = null!, _txtRemButton = null!, _txtRemAction = null!;
    private ComboBox _cmbRemKind = null!;
    private CheckBox _chkRemEnabled = null!;
    private TableLayoutPanel _remScheduleHost = null!;
    private Label _lblReminderStatus = null!;
    private RoundedButton _btnReminderSave = null!, _btnReminderRevert = null!;

    // Zamanlama tipine göre yeniden oluşturulan kontroller
    private DateTimePicker? _dtpRemDate, _dtpRemTime, _dtpRemFrom, _dtpRemTo;
    private TextBox? _txtRemTimes;
    private readonly CheckBox[] _chkRemDays = new CheckBox[7];
    private NumericUpDown? _numRemInterval;
    private ComboBox? _cmbRemUnit;
    private CheckBox? _chkRemActiveHours;
    private CheckedListBox? _clbRemSources;
    private readonly List<Reminder> _sourceChoices = new();
    private ComboBox? _cmbRemSourceRule;
    private NumericUpDown? _numRemDelay;
    private ComboBox? _cmbRemDelayUnit;
    private ComboBox? _cmbRemCountFrom;
    private CheckBox? _chkRemCountAutoDismiss;

    private const int EditorTabContentHeight = 470;

    // Paylaşılan yazı tipleri: her yeniden kurulumda yeni GDI nesnesi üretmemek için.
    private static readonly Font EditorFontBody = new("Segoe UI", 9.5f);
    private static readonly Font EditorFontSmall = new("Segoe UI", 9f);
    private static readonly Font EditorFontHint = new("Segoe UI", 8.5f);
    private static readonly Font EditorFontLabel = new("Segoe UI", 9.3f);

    private Reminder? _editingReminder;
    private bool _loadingReminder;

    // Düzenleyicinin son kaydedilmiş/yüklenmiş hali; kaydedilmemiş değişiklik tespiti için.
    private string? _cleanEditorSnapshot;
    private static readonly JsonSerializerOptions DraftJsonOptions = new() { IncludeFields = true };

    private string? SnapshotEditor()
    {
        try
        {
            var draft = CaptureReminderDraft();
            draft.EditingReminder = null;
            draft.TabIndex = 0;
            return JsonSerializer.Serialize(draft, DraftJsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private void MarkEditorClean() => _cleanEditorSnapshot = SnapshotEditor();

    private bool IsEditorDirty()
    {
        if (_cleanEditorSnapshot == null) return false;
        string? current = SnapshotEditor();
        return current != null && current != _cleanEditorSnapshot;
    }

    /// <summary>
    /// Kaydedilmemiş değişiklik varsa kullanıcıya sorar. False dönerse işlem iptal edilmelidir.
    /// </summary>
    private bool ConfirmDiscardEditorChanges()
    {
        if (!IsEditorDirty()) return true;
        var answer = MessageBox.Show(this,
            Strings.Get("MsgBox_UnsavedBody", Environment.NewLine),
            Strings.Get("MsgBox_UnsavedTitle"),
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel) return false;
        if (answer == DialogResult.No) return true;
        SaveReminderFromEditor();
        return !IsEditorDirty();
    }

    private sealed class ReminderEditorDraft
    {
        public Reminder? EditingReminder;
        public string Title = string.Empty;
        public string Name = string.Empty;
        public string Message = string.Empty;
        public string ButtonText = string.Empty;
        public string ActionUrl = string.Empty;
        public bool Enabled = true;
        public int KindIndex;
        public DateTime? Date;
        public DateTime? Time;
        public string? TimesText;
        public bool[] Days = new bool[7];
        public decimal? Interval;
        public int UnitIndex;
        public bool ActiveHours;
        public DateTime? From;
        public DateTime? To;
        public List<Guid> Sources = new();
        public int SourceRuleIndex;
        public decimal? Delay;
        public int DelayUnitIndex;
        public int CountFromIndex;
        public bool CountAutoDismiss;
        public int TabIndex;
        public Guid? PresetId;
        public AppearanceOverride? AppearanceOverride;
        public bool UseGlobalColorsWithTheme;
        public SnoozeSettings? Snooze;
        public List<ReminderAction> Actions = new();
        public List<Guid> TagIds = new();
    }

    private ReminderEditorDraft CaptureReminderDraft()
    {
        var draft = new ReminderEditorDraft
        {
            EditingReminder = _editingReminder,
            Title = _txtRemTitle.Text,
            Name = _txtRemName.Text,
            Message = _txtRemMessage.Text,
            ButtonText = _txtRemButton.Text,
            ActionUrl = _txtRemAction.Text,
            Enabled = _chkRemEnabled.Checked,
            KindIndex = Math.Max(0, _cmbRemKind.SelectedIndex),
            TimesText = _txtRemTimes?.Text,
            Interval = _numRemInterval?.Value,
            UnitIndex = _cmbRemUnit?.SelectedIndex ?? 0,
            ActiveHours = _chkRemActiveHours?.Checked == true,
            Date = _dtpRemDate?.Value,
            Time = _dtpRemTime?.Value,
            From = _dtpRemFrom?.Value,
            To = _dtpRemTo?.Value,
            SourceRuleIndex = Math.Max(0, _cmbRemSourceRule?.SelectedIndex ?? 0),
            Delay = _numRemDelay?.Value,
            DelayUnitIndex = _cmbRemDelayUnit?.SelectedIndex ?? 0,
            CountFromIndex = Math.Max(0, _cmbRemCountFrom?.SelectedIndex ?? 0),
            CountAutoDismiss = _chkRemCountAutoDismiss?.Checked ?? true,
            TabIndex = _remTabs?.SelectedIndex ?? 0,
            PresetId = _remPresetId,
            AppearanceOverride = _remOverride?.Clone(),
            UseGlobalColorsWithTheme = _remUseGlobalColors,
            Snooze = SnapshotSnoozeControls(),
            Actions = CloneEditorActions(),
            TagIds = GetEditorTagIds(),
        };
        for (int i = 0; i < draft.Days.Length; i++)
            draft.Days[i] = _chkRemDays[i]?.Checked == true;
        if (_clbRemSources != null)
        {
            for (int i = 0; i < _clbRemSources.Items.Count && i < _sourceChoices.Count; i++)
            {
                if (_clbRemSources.GetItemChecked(i))
                    draft.Sources.Add(_sourceChoices[i].Id);
            }
        }
        return draft;
    }

    private void RestoreReminderDraft(ReminderEditorDraft draft)
    {
        var editing = draft.EditingReminder;
        if (editing != null && _store.Reminders.IndexOf(editing) >= 0)
        {
            RefreshReminderList(editing.Id);
            int visibleIndex = _visibleReminders.IndexOf(editing);
            if (visibleIndex >= 0) SelectReminderInList(visibleIndex);
            LoadReminderIntoEditor(editing);
        }
        else
        {
            ClearReminderSelection();
            LoadReminderIntoEditor(null);
        }

        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            int kindIndex = Math.Clamp(draft.KindIndex, 0, ReminderKindLabelKeys.Length - 1);
            var kind = (ScheduleKind)kindIndex;
            _cmbRemKind.SelectedIndex = kindIndex;
            BuildReminderScheduleRows(BuildDraftTemplate(draft, kind), kind);

            _txtRemTitle.Text = draft.Title;
            _txtRemName.Text = draft.Name;
            _txtRemMessage.Text = draft.Message;
            _txtRemButton.Text = draft.ButtonText;
            _txtRemAction.Text = draft.ActionUrl;
            _chkRemEnabled.Checked = draft.Enabled;

            if (_dtpRemDate != null && draft.Date.HasValue) _dtpRemDate.Value = draft.Date.Value;
            if (_dtpRemTime != null && draft.Time.HasValue) _dtpRemTime.Value = draft.Time.Value;
            if (_txtRemTimes != null && draft.TimesText != null) _txtRemTimes.Text = draft.TimesText;
            for (int i = 0; i < draft.Days.Length; i++)
                if (_chkRemDays[i] != null) _chkRemDays[i].Checked = draft.Days[i];
            if (_numRemInterval != null && draft.Interval.HasValue)
                _numRemInterval.Value = Clamp(draft.Interval.Value, _numRemInterval);
            if (_cmbRemUnit != null && draft.UnitIndex >= 0 && draft.UnitIndex < _cmbRemUnit.Items.Count)
                _cmbRemUnit.SelectedIndex = draft.UnitIndex;
            if (_chkRemActiveHours != null)
            {
                _chkRemActiveHours.Checked = draft.ActiveHours;
                if (_dtpRemFrom != null) _dtpRemFrom.Enabled = draft.ActiveHours;
                if (_dtpRemTo != null) _dtpRemTo.Enabled = draft.ActiveHours;
            }
            if (_dtpRemFrom != null && draft.From.HasValue) _dtpRemFrom.Value = draft.From.Value;
            if (_dtpRemTo != null && draft.To.HasValue) _dtpRemTo.Value = draft.To.Value;
            if (_cmbRemSourceRule != null && draft.SourceRuleIndex >= 0 &&
                draft.SourceRuleIndex < _cmbRemSourceRule.Items.Count)
                _cmbRemSourceRule.SelectedIndex = draft.SourceRuleIndex;
            if (_numRemDelay != null && draft.Delay.HasValue)
                _numRemDelay.Value = Clamp(draft.Delay.Value, _numRemDelay);
            if (_cmbRemDelayUnit != null && draft.DelayUnitIndex >= 0 &&
                draft.DelayUnitIndex < _cmbRemDelayUnit.Items.Count)
                _cmbRemDelayUnit.SelectedIndex = draft.DelayUnitIndex;
            if (_cmbRemCountFrom != null && draft.CountFromIndex >= 0 &&
                draft.CountFromIndex < _cmbRemCountFrom.Items.Count)
                _cmbRemCountFrom.SelectedIndex = draft.CountFromIndex;
            if (_chkRemCountAutoDismiss != null)
            {
                _chkRemCountAutoDismiss.Checked = draft.CountAutoDismiss;
                _chkRemCountAutoDismiss.Enabled = (_cmbRemCountFrom?.SelectedIndex ?? 0) == (int)ChainCountFrom.Closed;
            }
            if (_clbRemSources != null)
            {
                for (int i = 0; i < _sourceChoices.Count; i++)
                    _clbRemSources.SetItemChecked(i, draft.Sources.Contains(_sourceChoices[i].Id));
            }

            _remPresetId = draft.PresetId;
            _remOverride = draft.AppearanceOverride?.Clone();
            _remUseGlobalColors = draft.UseGlobalColorsWithTheme;
            RestoreExtrasFromDraft(draft);
            RefreshReminderAppearanceUi();
            if (_remTabs != null && draft.TabIndex >= 0 && draft.TabIndex < _remTabs.TabPages.Count)
                _remTabs.SelectedIndex = draft.TabIndex;
        }
        finally
        {
            _loadingReminder = previous;
        }
        RefreshPreviewIfReminders();
    }

    private static int UnitMultiplier(int unitIndex) => unitIndex switch
    {
        1 => 60,
        2 => 3600,
        3 => 86400,
        _ => 1,
    };

    private static (int Value, int UnitIndex) DecomposeDuration(int seconds)
    {
        if (seconds <= 0) return (0, 0);
        int[] multipliers = { 1, 60, 3600, 86400 };
        for (int i = multipliers.Length - 1; i >= 0; i--)
        {
            if (seconds % multipliers[i] == 0)
                return (seconds / multipliers[i], i);
        }
        return (seconds, 0);
    }

    private TabPage MakeReminderTabPage(string titleKey)
    {
        return new TabPage(Strings.Get(titleKey))
        {
            BackColor = Color.White,
            Padding = new Padding(8, 6, 8, 6),
            UseVisualStyleBackColor = false,
        };
    }

    private static Panel MakeTabScrollHost()
    {
        return new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
    }

    private static TableLayoutPanel MakePageTable(int labelWidth = 130)
    {
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 0,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, labelWidth));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return table;
    }

    private static void AddPageRow(TableLayoutPanel table, int row, string label, Control input, int height = 42)
    {
        while (table.RowStyles.Count <= row)
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        table.RowStyles[row].Height = height;
        table.RowCount = Math.Max(table.RowCount, row + 1);

        var caption = new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = InkColor,
            BackColor = Color.White,
            Font = EditorFontLabel,
            Margin = new Padding(0, 0, 8, 0),
        };
        table.Controls.Add(caption, 0, row);
        input.Margin = input is CheckBox ? Padding.Empty : new Padding(0, 7, 8, 7);
        table.Controls.Add(input, 1, row);
    }

    private void HookReminderTextLive(TextBox box)
    {
        box.TextChanged += (_, _) =>
        {
            if (_loadingReminder || _appearanceLoading) return;
            UpdatePlaceholderWarning();
            RefreshPreviewIfReminders();
        };
    }

    private TableLayoutPanel? _contentTable;
    private RoundedButton _btnRemContentMore = null!;
    private bool _contentAdvancedOpen;

    /// <summary>Ad / düğme / adres satırlarını (7-9) açar veya kapatır.</summary>
    private void SetContentAdvanced(bool open)
    {
        if (_contentTable == null || open == _contentAdvancedOpen) return;
        _contentAdvancedOpen = open;
        _contentTable.SuspendLayout();
        for (int row = 7; row <= 9; row++)
        {
            _contentTable.RowStyles[row].Height = open ? 42 : 0;
            for (int col = 0; col < 2; col++)
            {
                var control = _contentTable.GetControlFromPosition(col, row);
                if (control != null) control.Visible = open;
            }
        }
        _btnRemContentMore.Text = Strings.Get(open ? "Btn_RemLess" : "Btn_RemMore");
        _contentTable.ResumeLayout(true);
    }

    private TabPage BuildReminderContentTab()
    {
        var page = MakeReminderTabPage("RemTab_Content");
        var scroll = MakeTabScrollHost();
        var table = MakePageTable(126);

        _txtRemTitle = MakeTextBox();
        _txtRemName = MakeTextBox();
        _txtRemMessage = MakeTextBox();
        _txtRemButton = MakeTextBox();
        _txtRemAction = MakeTextBox();
        _chkRemEnabled = MakeCheck(Strings.Get("Check_RemEnabled"));
        _chkRemEnabled.Checked = true;
        HookReminderTextLive(_txtRemTitle);
        HookReminderTextLive(_txtRemName);
        HookReminderTextLive(_txtRemMessage);
        HookReminderTextLive(_txtRemButton);
        HookReminderTextLive(_txtRemAction);
        foreach (var box in new[] { _txtRemTitle, _txtRemName, _txtRemMessage, _txtRemButton })
        {
            HookPlaceholderTarget(box);
        }
        _lastPlaceholderTarget = _txtRemMessage;

        _btnRemInsertPlaceholder = MakeSmallButton(Strings.Get("Btn_InsertPlaceholder"), 170);
        _btnRemInsertPlaceholder.Margin = new Padding(0, 4, 0, 4);
        _btnRemInsertPlaceholder.Click += (_, _) => ShowPlaceholderMenu();

        _lblRemPlaceholderWarning = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(190, 96, 20),
            Font = EditorFontHint,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false,
        };

        // Sık kullanılanlar önde; ad, düğme ve adres katlanan bölümde.
        AddPageRow(table, 0, Strings.Get("Label_RemTitle"), _txtRemTitle, 42);
        AddPageRow(table, 1, Strings.Get("Label_RemMessage"), _txtRemMessage, 42);
        AddPageRow(table, 2, string.Empty, _btnRemInsertPlaceholder, 38);
        AddPageRow(table, 3, string.Empty, _lblRemPlaceholderWarning, 30);
        AddPageRow(table, 4, Strings.Get("Label_RemTags"), BuildEditorTagSelector(), 96);
        AddPageRow(table, 5, string.Empty, _chkRemEnabled, 36);

        _btnRemContentMore = MakeSmallButton(Strings.Get("Btn_RemMore"), 150);
        _btnRemContentMore.Margin = new Padding(0, 4, 0, 4);
        _btnRemContentMore.Click += (_, _) => SetContentAdvanced(!_contentAdvancedOpen);
        AddPageRow(table, 6, string.Empty, _btnRemContentMore, 38);
        AddPageRow(table, 7, Strings.Get("Label_RemName"), _txtRemName, 42);
        AddPageRow(table, 8, Strings.Get("Label_RemButton"), _txtRemButton, 42);
        AddPageRow(table, 9, Strings.Get("Label_RemAction"), _txtRemAction, 42);
        _contentTable = table;
        _contentAdvancedOpen = true;
        SetContentAdvanced(false);

        scroll.Controls.Add(table);
        page.Controls.Add(scroll);
        return page;
    }

    private TabPage BuildReminderTimingTab()
    {
        var page = MakeReminderTabPage("RemTab_Timing");
        _remTimingPanel = MakeTabScrollHost();
        _remTimingTable = MakePageTable(100);

        _cmbRemKind = MakeCombo(GetReminderKindNames());
        _cmbRemKind.SelectedIndex = 0;
        _cmbRemKind.SelectedIndexChanged += (_, _) =>
        {
            if (_loadingReminder || _remScheduleHost == null) return;
            BuildReminderScheduleRows(null, (ScheduleKind)Math.Max(0, _cmbRemKind.SelectedIndex));
        };
        AddPageRow(_remTimingTable, 0, Strings.Get("Label_RemKind"), _cmbRemKind, 42);

        _remScheduleHost = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 2,
            RowCount = 0,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            Height = 100,
        };
        _remScheduleHost.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        _remScheduleHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        while (_remTimingTable.RowStyles.Count <= 1)
            _remTimingTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        _remTimingTable.RowCount = 2;
        _remTimingTable.Controls.Add(_remScheduleHost, 0, 1);
        _remTimingTable.SetColumnSpan(_remScheduleHost, 2);

        _remTimingPanel.Controls.Add(_remTimingTable);
        page.Controls.Add(_remTimingPanel);
        return page;
    }

    private TabPage BuildReminderSnoozeTab() => BuildReminderSnoozeActionsTab();

    private static Reminder BuildDraftTemplate(ReminderEditorDraft draft, ScheduleKind kind)
    {
        var template = new Reminder { Id = draft.EditingReminder?.Id ?? Guid.Empty, Kind = kind };
        switch (kind)
        {
            case ScheduleKind.OneTime:
                if (draft.Date.HasValue && draft.Time.HasValue)
                {
                    DateTime d = draft.Date.Value.Date;
                    DateTime t = draft.Time.Value;
                    template.OneTimeAt = new DateTime(d.Year, d.Month, d.Day, t.Hour, t.Minute, t.Second);
                }
                break;

            case ScheduleKind.Daily:
                foreach (string part in (draft.TimesText ?? string.Empty)
                             .Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (ReminderSchedule.TryParseTimeOfDay(part, out var time))
                        template.Times.Add(ReminderSchedule.FormatTime(time));
                }
                for (int i = 0; i < ReminderDayOrder.Length; i++)
                    if (draft.Days[i]) template.Days.Add(ReminderDayOrder[i]);
                break;

            case ScheduleKind.Interval:
                int value = Math.Max(1, (int)(draft.Interval ?? 30));
                int seconds = Math.Clamp(value * UnitMultiplier(draft.UnitIndex), 1, ReminderSchedule.MaxIntervalSeconds);
                template.IntervalSeconds = seconds;
                template.IntervalMinutes = seconds % 60 == 0 ? seconds / 60 : 0;
                template.UseActiveHours = draft.ActiveHours;
                if (draft.From.HasValue) template.ActiveFrom = ReminderSchedule.FormatTime(draft.From.Value.TimeOfDay);
                if (draft.To.HasValue) template.ActiveTo = ReminderSchedule.FormatTime(draft.To.Value.TimeOfDay);
                break;

            case ScheduleKind.Chained:
                template.Sources = draft.Sources.Distinct().ToList();
                template.SourceRule = (ChainSourceRule)Math.Clamp(draft.SourceRuleIndex, 0, 1);
                int delayValue = Math.Max(0, (int)(draft.Delay ?? 0));
                long delaySeconds = (long)delayValue * UnitMultiplier(draft.DelayUnitIndex);
                template.DelaySeconds = (int)Math.Clamp(delaySeconds, 0, ReminderSchedule.MaxDelaySeconds);
                template.CountFrom = (ChainCountFrom)Math.Clamp(draft.CountFromIndex, 0, 3);
                template.CountAutoDismiss = draft.CountAutoDismiss;
                break;
        }
        return template;
    }

    private void LoadReminderIntoEditor(Reminder? reminder)
    {
        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            _editingReminder = reminder;
            _cardReminderEditor.Title = reminder == null ? Strings.Get("EditorTitleNew") : Strings.Get("EditorTitleEdit");
            _cardReminderEditor.Invalidate();

            _txtRemTitle.Text = reminder?.Title ?? Strings.Get("DefaultRemTitleInEditor");
            _txtRemName.Text = reminder?.Name ?? _config.Name;
            _txtRemMessage.Text = reminder?.Message ?? Strings.Get("DefaultRemMessageInEditor");
            _txtRemButton.Text = reminder?.ButtonText ?? Strings.Get("DefaultRemButtonInEditor");
            _txtRemAction.Text = reminder?.ActionUrl ?? string.Empty;
            _chkRemEnabled.Checked = reminder?.Enabled ?? true;
            SetContentAdvanced(reminder != null &&
                (!string.IsNullOrWhiteSpace(reminder.ActionUrl) ||
                 !string.Equals(reminder.Name ?? string.Empty, _config.Name ?? string.Empty, StringComparison.Ordinal) ||
                 !string.Equals(reminder.ButtonText, Strings.Get("DefaultButtonText"), StringComparison.Ordinal)));

            int kindIndex = reminder == null ? 0 : (int)reminder.Kind;
            if (kindIndex < 0 || kindIndex >= ReminderKindLabelKeys.Length) kindIndex = 0;
            if (_cmbRemKind.SelectedIndex != kindIndex)
                _cmbRemKind.SelectedIndex = kindIndex;

            BuildReminderScheduleRows(reminder, (ScheduleKind)kindIndex);

            _remPresetId = reminder?.PresetId;
            _remOverride = reminder?.AppearanceOverride?.Clone();
            _remUseGlobalColors = reminder?.UseGlobalColorsWithTheme ?? false;
            LoadExtrasIntoEditor(reminder);
            RefreshReminderAppearanceUi();

            _lblReminderStatus.Text = reminder == null
                ? Strings.Get("Status_NewRem")
                : Strings.Get("Status_EditRem");
            MarkEditorClean();
        }
        finally
        {
            _loadingReminder = previous;
        }
        RefreshPreviewIfReminders();
    }

    private void BuildReminderScheduleRows(Reminder? source, ScheduleKind kind)
    {
        _remScheduleHost.SuspendLayout();
        try
        {
            _remScheduleHost.Controls.Clear();
            _remScheduleHost.RowStyles.Clear();
            _remScheduleHost.RowCount = 0;

            _dtpRemDate = null;
            _dtpRemTime = null;
            _dtpRemFrom = null;
            _dtpRemTo = null;
            _txtRemTimes = null;
            _numRemInterval = null;
            _cmbRemUnit = null;
            _chkRemActiveHours = null;
            _clbRemSources = null;
            _cmbRemSourceRule = null;
            _numRemDelay = null;
            _cmbRemDelayUnit = null;
            _cmbRemCountFrom = null;
            _chkRemCountAutoDismiss = null;
            _sourceChoices.Clear();
            for (int i = 0; i < _chkRemDays.Length; i++) _chkRemDays[i] = null!;

            int row = 0;
            int totalHeight = 0;
            void Add(string label, Control input, int height = 44)
            {
                _remScheduleHost.RowCount = row + 1;
                _remScheduleHost.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
                AddScheduleRow(row, label, input);
                row++;
                totalHeight += height;
            }

            switch (kind)
            {
                case ScheduleKind.OneTime:
                    BuildOneTimeRows(source, Add);
                    break;
                case ScheduleKind.Daily:
                    BuildDailyRows(source, Add);
                    break;
                case ScheduleKind.Interval:
                    BuildIntervalRows(source, Add);
                    break;
                default: // Chained
                    BuildChainedRows(source, Add);
                    break;
            }

            _remScheduleHost.Height = totalHeight;
            if (_remTimingTable != null && _remTimingTable.RowStyles.Count > 1)
            {
                _remTimingTable.RowStyles[1].Height = totalHeight;
                _remScheduleHost.Height = totalHeight;
                _remTimingTable.PerformLayout();
                _remTimingPanel?.PerformLayout();
            }
        }
        finally
        {
            _remScheduleHost.ResumeLayout(true);
        }
    }

    private void BuildOneTimeRows(Reminder? source, Action<string, Control, int> Add)
    {
        // Seçici, Kind bilgisini kendi penceresi oluşunca düşürür; baştan düşürülmezse düzenleyici değişmiş görünür.
        DateTime initial = DateTime.SpecifyKind(source?.OneTimeAt ?? NextRoundHour(), DateTimeKind.Unspecified);
        _dtpRemDate = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Width = 132,
            Font = EditorFontBody,
            Value = initial.Date >= DateTimePicker.MinDateTime ? initial.Date : DateTime.Today,
            Margin = new Padding(0, 8, 8, 8),
            Anchor = AnchorStyles.Left,
        };
        _dtpRemTime = new DateTimePicker
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "HH:mm:ss",
            ShowUpDown = true,
            Width = 104,
            Font = EditorFontBody,
            Value = new DateTime(2000, 1, 1, initial.Hour, initial.Minute, initial.Second),
            Margin = new Padding(0, 8, 0, 8),
            Anchor = AnchorStyles.Left,
        };
        Add(Strings.Get("Label_RemDateTime"), MakeFlowRow(_dtpRemDate, _dtpRemTime), 46);
    }

    private void BuildDailyRows(Reminder? source, Action<string, Control, int> Add)
    {
        var parsedTimes = source != null ? ReminderSchedule.GetTimes(source) : new List<TimeSpan>();
        string timesText = parsedTimes.Count > 0
            ? string.Join(", ", parsedTimes.Select(ReminderSchedule.FormatTime))
            : "09:00";
        _txtRemTimes = MakeTextBox();
        _txtRemTimes.Text = timesText;
        _txtRemTimes.Margin = new Padding(0, 7, 0, 7);
        Add(Strings.Get("Label_RemTimes"), _txtRemTimes, 42);

        var daysFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        HashSet<DayOfWeek>? selectedDays = source?.Days is { Count: > 0 } list
            ? new HashSet<DayOfWeek>(list)
            : null;
        for (int i = 0; i < ReminderDayOrder.Length; i++)
        {
            var check = new CheckBox
            {
                Text = GetReminderDayShortName(i),
                AutoSize = true,
                Font = EditorFontSmall,
                ForeColor = InkColor,
                Checked = selectedDays == null || selectedDays.Contains(ReminderDayOrder[i]),
                Margin = new Padding(0, 3, 8, 0),
            };
            _chkRemDays[i] = check;
            daysFlow.Controls.Add(check);
        }
        Add(Strings.Get("Label_RemDays"), daysFlow, 50);

        var hint = new Label
        {
            Text = Strings.Get("Hint_RemTimes"),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = MutedColor,
            Font = EditorFontHint,
        };
        Add(string.Empty, hint, 34);
    }

    private void BuildIntervalRows(Reminder? source, Action<string, Control, int> Add)
    {
        int seconds = source != null ? ReminderSchedule.GetIntervalSeconds(source) : 30 * 60;
        int unitIndex = seconds % 3600 == 0 && seconds >= 3600 ? 2
            : seconds % 60 == 0 ? 1 : 0;
        int unitValue = seconds / UnitMultiplier(unitIndex);

        _numRemInterval = MakeNumber(1, ReminderSchedule.MaxIntervalSeconds, 1, 0);
        _numRemInterval.Value = Clamp(unitValue, _numRemInterval);
        _numRemInterval.Margin = new Padding(0, 8, 6, 8);
        _numRemInterval.Width = 100;

        _cmbRemUnit = MakeCombo(new[]
        {
            Strings.Get("Schedule_UnitSecond"),
            Strings.Get("Schedule_UnitMinute"),
            Strings.Get("Schedule_UnitHour"),
        });
        _cmbRemUnit.Width = 100;
        _cmbRemUnit.Anchor = AnchorStyles.Left;
        _cmbRemUnit.Margin = new Padding(0, 8, 0, 8);
        _cmbRemUnit.SelectedIndex = unitIndex;
        Add(Strings.Get("Label_RemInterval"), MakeFlowRow(_numRemInterval, _cmbRemUnit), 44);

        bool useWindow = source?.UseActiveHours ?? false;
        _chkRemActiveHours = MakeCheck(Strings.Get("Label_RemActiveHours"));
        _chkRemActiveHours.Checked = useWindow;
        Add(Strings.Get("Label_RemActiveHours"), _chkRemActiveHours, 42);

        TimeSpan from = ReminderSchedule.TryParseTimeOfDay(source?.ActiveFrom, out var parsedFrom)
            ? parsedFrom
            : new TimeSpan(9, 0, 0);
        TimeSpan to = ReminderSchedule.TryParseTimeOfDay(source?.ActiveTo, out var parsedTo)
            ? parsedTo
            : new TimeSpan(18, 0, 0);

        _dtpRemFrom = MakeTimePicker(from);
        _dtpRemTo = MakeTimePicker(to);
        _dtpRemFrom.Enabled = useWindow;
        _dtpRemTo.Enabled = useWindow;
        var activeCheck = _chkRemActiveHours;
        activeCheck.CheckedChanged += (_, _) =>
        {
            if (_dtpRemFrom != null) _dtpRemFrom.Enabled = activeCheck.Checked;
            if (_dtpRemTo != null) _dtpRemTo.Enabled = activeCheck.Checked;
        };

        var separator = new Label
        {
            Text = Strings.Get("Schedule_Separator"),
            AutoSize = true,
            ForeColor = MutedColor,
            Margin = new Padding(3, 9, 3, 0),
        };
        Add(Strings.Get("Label_RemActiveWindow"), MakeFlowRow(_dtpRemFrom, separator, _dtpRemTo), 46);
    }

    private void BuildChainedRows(Reminder? source, Action<string, Control, int> Add)
    {
        Guid ownerId = source != null && source.Id != Guid.Empty
            ? source.Id
            : _editingReminder?.Id ?? Guid.Empty;
        var excluded = new HashSet<Guid>();
        if (ownerId != Guid.Empty && _store.Reminders.Any(r => r.Id == ownerId))
        {
            excluded.Add(ownerId);
            foreach (var candidate in _store.Reminders)
            {
                if (candidate.Id == ownerId) continue;
                if (ChainEngine.WouldCreateCycle(_store.Reminders, ownerId, new[] { candidate.Id }))
                    excluded.Add(candidate.Id);
            }
        }

        _sourceChoices.AddRange(_store.Reminders
            .Where(r => !excluded.Contains(r.Id) && r.Id != Guid.Empty)
            .OrderBy(r => string.IsNullOrWhiteSpace(r.Title) ? 1 : 0)
            .ThenBy(r => r.Title, StringComparer.CurrentCultureIgnoreCase));

        _clbRemSources = new CheckedListBox
        {
            CheckOnClick = true,
            IntegralHeight = false,
            Height = 76,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Font = EditorFontSmall,
            BorderStyle = BorderStyle.FixedSingle,
        };
        foreach (var candidate in _sourceChoices)
        {
            string label = string.IsNullOrWhiteSpace(candidate.Title)
                ? Strings.Get("DrawItem_NoTitle")
                : candidate.Title;
            _clbRemSources.Items.Add(label, source?.Sources?.Contains(candidate.Id) == true);
        }
        Add(Strings.Get("Label_RemSources"), _clbRemSources, 84);

        _cmbRemSourceRule = MakeCombo(new[]
        {
            Strings.Get("Rule_Any"),
            Strings.Get("Rule_All"),
        });
        _cmbRemSourceRule.SelectedIndex = (int)(source?.SourceRule ?? ChainSourceRule.Any);
        Add(Strings.Get("Label_RemSourceRule"), _cmbRemSourceRule, 42);

        int delaySeconds = source == null ? 30 : Math.Max(0, source.DelaySeconds);
        var (delayValue, delayUnit) = DecomposeDuration(delaySeconds);
        _numRemDelay = MakeNumber(0, 100000, 1, 0);
        _numRemDelay.Value = Clamp(delayValue, _numRemDelay);
        _numRemDelay.Width = 100;
        _numRemDelay.Margin = new Padding(0, 8, 6, 8);
        _cmbRemDelayUnit = MakeCombo(new[]
        {
            Strings.Get("Schedule_UnitSecond"),
            Strings.Get("Schedule_UnitMinute"),
            Strings.Get("Schedule_UnitHour"),
            Strings.Get("Schedule_UnitDay"),
        });
        _cmbRemDelayUnit.Width = 100;
        _cmbRemDelayUnit.Anchor = AnchorStyles.Left;
        _cmbRemDelayUnit.Margin = new Padding(0, 8, 0, 8);
        _cmbRemDelayUnit.SelectedIndex = delayUnit;
        Add(Strings.Get("Label_RemDelay"), MakeFlowRow(_numRemDelay, _cmbRemDelayUnit), 42);

        _cmbRemCountFrom = MakeCombo(new[]
        {
            Strings.Get("CountFrom_Opened"),
            Strings.Get("CountFrom_Closed"),
            Strings.Get("CountFrom_ActionInvoked"),
            Strings.Get("CountFrom_SnoozeReopened"),
        });
        int countFrom = (int)(source?.CountFrom ?? ChainCountFrom.Opened);
        if (countFrom < 0 || countFrom >= _cmbRemCountFrom.Items.Count) countFrom = 0;
        _cmbRemCountFrom.SelectedIndex = countFrom;
        Add(Strings.Get("Label_RemCountFrom"), _cmbRemCountFrom, 42);

        _chkRemCountAutoDismiss = MakeCheck(Strings.Get("Label_RemCountAutoDismiss"));
        _chkRemCountAutoDismiss.Checked = source?.CountAutoDismiss ?? true;
        _chkRemCountAutoDismiss.Enabled = countFrom == (int)ChainCountFrom.Closed;
        _cmbRemCountFrom.SelectedIndexChanged += (_, _) =>
        {
            if (_chkRemCountAutoDismiss != null)
                _chkRemCountAutoDismiss.Enabled =
                    (_cmbRemCountFrom?.SelectedIndex ?? 0) == (int)ChainCountFrom.Closed;
        };
        Add(string.Empty, _chkRemCountAutoDismiss, 36);

        var hint = new Label
        {
            Text = Strings.Get("Hint_RemChainAll"),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = MutedColor,
            Font = EditorFontHint,
        };
        Add(string.Empty, hint, 72);
    }

    private void AddScheduleRow(int row, string label, Control input)
    {
        var caption = new Label
        {
            Text = label,
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = InkColor,
            Font = EditorFontLabel,
            Margin = new Padding(0, 0, 8, 0),
            AutoSize = false,
        };
        _remScheduleHost.Controls.Add(caption, 0, row);
        input.Margin = input is CheckBox ? Padding.Empty : new Padding(0, 0, 0, 0);
        _remScheduleHost.Controls.Add(input, 1, row);
    }

    private static FlowLayoutPanel MakeFlowRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        foreach (var control in controls)
            row.Controls.Add(control);
        return row;
    }

    private static DateTimePicker MakeTimePicker(TimeSpan time) => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "HH:mm:ss",
        ShowUpDown = true,
        Width = 96,
        Font = EditorFontBody,
        Value = new DateTime(2000, 1, 1, time.Hours, time.Minutes, time.Seconds),
        Margin = new Padding(0, 8, 0, 8),
        Anchor = AnchorStyles.Left,
    };

    private static DateTime NextRoundHour()
    {
        var next = DateTime.Now.AddHours(1);
        return new DateTime(next.Year, next.Month, next.Day, next.Hour, 0, 0);
    }
}
