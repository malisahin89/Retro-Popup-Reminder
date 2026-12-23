using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using RetroPopup.Properties;

using RetroPopup.Models;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    // Hatırlatıcı düzenleyici
    private CardPanel _cardReminderEditor = null!;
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

    private Reminder? _editingReminder;
    private bool _loadingReminder;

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
        };
        for (int i = 0; i < draft.Days.Length; i++)
            draft.Days[i] = _chkRemDays[i]?.Checked == true;
        return draft;
    }

    private void RestoreReminderDraft(ReminderEditorDraft draft)
    {
        var editing = draft.EditingReminder;
        if (editing != null && _store.Reminders.IndexOf(editing) >= 0)
        {
            int index = _store.Reminders.IndexOf(editing);
            RefreshReminderList(editing.Id);
            SelectReminderInList(index);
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
        }
        finally
        {
            _loadingReminder = previous;
        }
    }

    private static Reminder BuildDraftTemplate(ReminderEditorDraft draft, ScheduleKind kind)
    {
        var template = new Reminder { Kind = kind };
        switch (kind)
        {
            case ScheduleKind.OneTime:
                if (draft.Date.HasValue && draft.Time.HasValue)
                    template.OneTimeAt = draft.Date.Value.Date + draft.Time.Value.TimeOfDay;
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

            default:
                int interval = Math.Max(1, (int)(draft.Interval ?? 30));
                template.IntervalMinutes = Math.Max(1, draft.UnitIndex == 1 ? interval * 60 : interval);
                template.UseActiveHours = draft.ActiveHours;
                if (draft.From.HasValue)
                    template.ActiveFrom = $"{draft.From.Value.Hour:00}:{draft.From.Value.Minute:00}";
                if (draft.To.HasValue)
                    template.ActiveTo = $"{draft.To.Value.Hour:00}:{draft.To.Value.Minute:00}";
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

            int kindIndex = reminder == null ? 0 : (int)reminder.Kind;
            if (kindIndex < 0 || kindIndex >= ReminderKindLabelKeys.Length) kindIndex = 0;
            if (_cmbRemKind.SelectedIndex != kindIndex)
                _cmbRemKind.SelectedIndex = kindIndex;

            BuildReminderScheduleRows(reminder, (ScheduleKind)kindIndex);
            _lblReminderStatus.Text = reminder == null
                ? Strings.Get("Status_NewRem")
                : Strings.Get("Status_EditRem");
        }
        finally
        {
            _loadingReminder = previous;
        }
    }

    private void BuildReminderScheduleRows(Reminder? source, ScheduleKind kind)
    {
        _remScheduleHost.SuspendLayout();
        try
        {
            _remScheduleHost.Controls.Clear();
            _remScheduleHost.RowStyles.Clear();

            _dtpRemDate = null;
            _dtpRemTime = null;
            _dtpRemFrom = null;
            _dtpRemTo = null;
            _txtRemTimes = null;
            _numRemInterval = null;
            _cmbRemUnit = null;
            _chkRemActiveHours = null;
            for (int i = 0; i < _chkRemDays.Length; i++) _chkRemDays[i] = null!;

            _remScheduleHost.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            _remScheduleHost.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            _remScheduleHost.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            switch (kind)
            {
                case ScheduleKind.OneTime:
                {
                    DateTime initial = source?.OneTimeAt ?? NextRoundHour();
                    _dtpRemDate = new DateTimePicker
                    {
                        Format = DateTimePickerFormat.Custom,
                        CustomFormat = "dd.MM.yyyy",
                        Width = 132,
                        Font = new Font("Segoe UI", 9.5f),
                        Value = initial.Date >= DateTimePicker.MinDateTime ? initial.Date : DateTime.Today,
                        Margin = new Padding(0, 8, 8, 8),
                        Anchor = AnchorStyles.Left,
                    };
                    _dtpRemTime = new DateTimePicker
                    {
                        Format = DateTimePickerFormat.Custom,
                        CustomFormat = "HH:mm",
                        ShowUpDown = true,
                        Width = 86,
                        Font = new Font("Segoe UI", 9.5f),
                        Value = new DateTime(2000, 1, 1, initial.Hour, initial.Minute, 0),
                        Margin = new Padding(0, 8, 0, 8),
                        Anchor = AnchorStyles.Left,
                    };
                    AddScheduleRow(0, Strings.Get("Label_RemDateTime"), MakeFlowRow(_dtpRemDate, _dtpRemTime));
                    break;
                }

                case ScheduleKind.Daily:
                {
                    var parsedTimes = source != null ? ReminderSchedule.GetTimes(source) : new List<TimeSpan>();
                    string timesText = parsedTimes.Count > 0
                        ? string.Join(", ", parsedTimes.Select(ReminderSchedule.FormatTime))
                        : "09:00";
                    _txtRemTimes = MakeTextBox();
                    _txtRemTimes.Text = timesText;
                    _txtRemTimes.Margin = new Padding(0, 7, 0, 7);
                    AddScheduleRow(0, Strings.Get("Label_RemTimes"), _txtRemTimes);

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
                            Font = new Font("Segoe UI", 9f),
                            ForeColor = InkColor,
                            Checked = selectedDays == null || selectedDays.Contains(ReminderDayOrder[i]),
                            Margin = new Padding(0, 3, 8, 0),
                        };
                        _chkRemDays[i] = check;
                        daysFlow.Controls.Add(check);
                    }
                    AddScheduleRow(1, Strings.Get("Label_RemDays"), daysFlow);

                    var hint = new Label
                    {
                        Text = Strings.Get("Hint_RemTimes"),
                        Dock = DockStyle.Fill,
                        TextAlign = ContentAlignment.MiddleLeft,
                        ForeColor = MutedColor,
                        Font = new Font("Segoe UI", 8.5f),
                    };
                    AddScheduleRow(2, string.Empty, hint);
                    break;
                }

                default:
                {
                    int minutes = Math.Max(1, source?.IntervalMinutes ?? 30);
                    bool useHours = source != null && minutes >= 60 && minutes % 60 == 0;

                    _numRemInterval = MakeNumber(1, 999, 1, 0);
                    _numRemInterval.Value = Clamp(useHours ? minutes / 60 : minutes, _numRemInterval);
                    _numRemInterval.Margin = new Padding(0, 8, 6, 8);

                    _cmbRemUnit = MakeCombo(new[] { Strings.Get("Schedule_UnitMinute"), Strings.Get("Schedule_UnitHour") });
                    _cmbRemUnit.Width = 92;
                    _cmbRemUnit.Anchor = AnchorStyles.Left;
                    _cmbRemUnit.Margin = new Padding(0, 8, 0, 8);
                    _cmbRemUnit.SelectedIndex = useHours ? 1 : 0;
                    AddScheduleRow(0, Strings.Get("Label_RemInterval"), MakeFlowRow(_numRemInterval, _cmbRemUnit));

                    bool useWindow = source?.UseActiveHours ?? false;
                    _chkRemActiveHours = MakeCheck(Strings.Get("Label_RemActiveHours"));
                    _chkRemActiveHours.Checked = useWindow;
                    AddScheduleRow(1, Strings.Get("Label_RemActiveHours"), _chkRemActiveHours);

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
                    AddScheduleRow(2, Strings.Get("Label_RemActiveWindow"), MakeFlowRow(_dtpRemFrom, separator, _dtpRemTo));
                    break;
                }
            }
        }
        finally
        {
            _remScheduleHost.ResumeLayout(true);
        }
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
            Font = new Font("Segoe UI", 9.3f),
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
        CustomFormat = "HH:mm",
        ShowUpDown = true,
        Width = 78,
        Font = new Font("Segoe UI", 9.5f),
        Value = new DateTime(2000, 1, 1, time.Hours, time.Minutes, 0),
        Margin = new Padding(0, 8, 0, 8),
        Anchor = AnchorStyles.Left,
    };

    private static DateTime NextRoundHour()
    {
        var next = DateTime.Now.AddHours(1);
        return new DateTime(next.Year, next.Month, next.Day, next.Hour, 0, 0);
    }
}
