using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using RetroPopup.Properties;

using RetroPopup.Models;
using RetroPopup.Services;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    private static readonly DayOfWeek[] ReminderDayOrder =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
    };

    private static readonly string[] ReminderDayLabelKeys =
    {
        "DayShort_Pzt", "DayShort_Sal", "DayShort_Car", "DayShort_Per",
        "DayShort_Cum", "DayShort_Cmt", "DayShort_Paz",
    };

    private static readonly string[] ReminderKindLabelKeys =
    {
        "RemKind_OneTime",
        "RemKind_Daily",
        "RemKind_Interval",
    };

    private static readonly Font ReminderTitleFont = new("Segoe UI Semibold", 9.3f, FontStyle.Bold);
    private static readonly Font ReminderSubFont = new("Segoe UI", 8.3f);
    private static readonly SolidBrush ReminderRowBrush = new(Color.FromArgb(249, 250, 252));
    private static readonly SolidBrush ReminderSelectedRowBrush = new(Color.FromArgb(232, 241, 252));
    private static readonly Pen ReminderDividerPen = new(Color.FromArgb(235, 238, 243));

    private static string[] GetReminderKindNames() =>
        ReminderKindLabelKeys.Select(key => Strings.Get(key)).ToArray();

    private static string GetReminderDayShortName(int index) => Strings.Get(ReminderDayLabelKeys[index]);

    private ReminderStore _store = new();
    private bool _startupWithWindows;

    // Hatırlatıcı listesi
    private ListBox _lstReminders = null!;
    private Label _lblReminderEmpty = null!;
    private RoundedButton _btnReminderNew = null!, _btnReminderDelete = null!, _btnReminderTest = null!;

    // ===== HATIRLATICI BÖLÜMÜ =====

    private Control BuildRemindersSection()
    {
        // --- Liste kartı ---
        var listRows = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        listRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        listRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 174));
        listRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        var listHost = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 8),
            BackColor = Color.FromArgb(249, 250, 252),
        };

        _lstReminders = new BufferedListBox
        {
            Dock = DockStyle.Fill,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 46,
            IntegralHeight = false,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9f),
            BackColor = Color.FromArgb(249, 250, 252),
            ForeColor = InkColor,
        };
        _lstReminders.DrawItem += OnReminderDrawItem;
        _lstReminders.SelectedIndexChanged += (_, _) =>
        {
            if (_loadingReminder) return;
            int index = _lstReminders.SelectedIndex;
            Reminder? selected = index >= 0 && index < _store.Reminders.Count
                ? _store.Reminders[index]
                : null;
            LoadReminderIntoEditor(selected);
        };

        _lblReminderEmpty = new Label
        {
            Dock = DockStyle.Fill,
            Text = Strings.Get("EmptyListText"),
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 9f),
            BackColor = Color.FromArgb(249, 250, 252),
            Visible = false,
        };

        listHost.Controls.Add(_lstReminders);
        listHost.Controls.Add(_lblReminderEmpty);
        _lblReminderEmpty.BringToFront();
        listRows.Controls.Add(listHost, 0, 0);

        _btnReminderNew = MakeSmallButton(Strings.Get("BtnRemNew"), 70);
        _btnReminderNew.Click += (_, _) =>
        {
            ClearReminderSelection();
            LoadReminderIntoEditor(null);
        };
        _btnReminderDelete = MakeSmallButton(Strings.Get("BtnRemDelete"), 60);
        _btnReminderDelete.Click += (_, _) => DeleteSelectedReminder();
        _btnReminderTest = MakeSmallButton(Strings.Get("BtnRemTest"), 118);
        _btnReminderTest.Click += (_, _) => TestSelectedReminder();

        var listButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        foreach (var button in new[] { _btnReminderNew, _btnReminderDelete, _btnReminderTest })
        {
            button.Margin = new Padding(0, 4, 8, 0);
            listButtons.Controls.Add(button);
        }
        listRows.Controls.Add(listButtons, 0, 1);

        var listCard = MakeCard(Strings.Get("Card_RemindersTitle"),
            Strings.Get("Card_RemindersSubtitle"),
            listRows, 174 + 44);

        // --- Düzenleyici kartı ---
        _txtRemTitle = MakeTextBox();
        _txtRemName = MakeTextBox();
        _txtRemMessage = MakeTextBox();
        _txtRemButton = MakeTextBox();
        _txtRemAction = MakeTextBox();

        _cmbRemKind = MakeCombo(GetReminderKindNames());
        _cmbRemKind.SelectedIndex = 0;
        _cmbRemKind.SelectedIndexChanged += (_, _) =>
        {
            if (_loadingReminder) return;
            BuildReminderScheduleRows(null, (ScheduleKind)Math.Max(0, _cmbRemKind.SelectedIndex));
        };

        _chkRemEnabled = MakeCheck(Strings.Get("Check_RemEnabled"));
        _chkRemEnabled.Checked = true;

        int[] editorHeights = { 40, 40, 40, 40, 40, 40, 140, 32, 44 };
        var editorTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = editorHeights.Length,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        editorTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        editorTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int height in editorHeights)
            editorTable.RowStyles.Add(new RowStyle(SizeType.Absolute, height));

        AddRow(editorTable, 0, Strings.Get("Label_RemTitle"), _txtRemTitle);
        AddRow(editorTable, 1, Strings.Get("Label_RemName"), _txtRemName);
        AddRow(editorTable, 2, Strings.Get("Label_RemMessage"), _txtRemMessage);
        AddRow(editorTable, 3, Strings.Get("Label_RemButton"), _txtRemButton);
        AddRow(editorTable, 4, Strings.Get("Label_RemAction"), _txtRemAction);
        AddRow(editorTable, 5, Strings.Get("Label_RemKind"), _cmbRemKind);

        _remScheduleHost = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        _remScheduleHost.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        _remScheduleHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editorTable.Controls.Add(_remScheduleHost, 0, 6);
        editorTable.SetColumnSpan(_remScheduleHost, 2);

        AddRow(editorTable, 7, string.Empty, _chkRemEnabled);

        _btnReminderSave = MakeSmallButton(Strings.Get("BtnRemSave"), 92);
        _btnReminderSave.FillColor = AccentColor;
        _btnReminderSave.HoverFillColor = Color.FromArgb(0, 104, 190);
        _btnReminderSave.BorderColor = Color.Transparent;
        _btnReminderSave.TextColor = Color.White;
        _btnReminderSave.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        _btnReminderSave.Click += (_, _) => SaveReminderFromEditor();

        _btnReminderRevert = MakeSmallButton(Strings.Get("BtnRemRevert"), 78);
        _btnReminderRevert.Click += (_, _) => ReloadEditorFromSelection();

        var editorButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        _btnReminderSave.Margin = new Padding(8, 4, 0, 0);
        _btnReminderRevert.Margin = new Padding(0, 4, 0, 0);
        editorButtons.Controls.Add(_btnReminderSave);
        editorButtons.Controls.Add(_btnReminderRevert);

        _lblReminderStatus = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.5f),
            AutoSize = false,
        };

        var buttonRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        buttonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        buttonRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        buttonRow.Controls.Add(_lblReminderStatus, 0, 0);
        buttonRow.Controls.Add(editorButtons, 1, 0);
        editorTable.Controls.Add(buttonRow, 0, 8);
        editorTable.SetColumnSpan(buttonRow, 2);

        _cardReminderEditor = MakeCard(Strings.Get("Card_RemEditorTitle"),
            Strings.Get("Card_RemEditorSubtitle"),
            editorTable, editorHeights.Sum());

        return MakeSection(listCard, _cardReminderEditor);
    }

    private void InitializeRemindersUi()
    {
        RefreshReminderList(null);
        if (_store.Reminders.Count > 0)
        {
            SelectReminderInList(0);
            LoadReminderIntoEditor(_store.Reminders[0]);
        }
        else
        {
            LoadReminderIntoEditor(null);
        }
    }

    private void RefreshReminderList(Guid? selectId)
    {
        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            _lstReminders.BeginUpdate();
            _lstReminders.Items.Clear();

            int selectIndex = -1;
            for (int i = 0; i < _store.Reminders.Count; i++)
            {
                var reminder = _store.Reminders[i];
                _lstReminders.Items.Add(reminder);
                if (selectId.HasValue && reminder.Id == selectId.Value)
                    selectIndex = i;
            }

            if (_lstReminders.Items.Count == 0)
            {
                _lstReminders.ClearSelected();
            }
            else
            {
                if (selectIndex < 0) selectIndex = 0;
                _lstReminders.SelectedIndex = selectIndex;
            }
            _lstReminders.EndUpdate();
            UpdateReminderEmptyState();
        }
        finally
        {
            _loadingReminder = previous;
        }
    }

    private void UpdateReminderEmptyState()
    {
        bool empty = _lstReminders.Items.Count == 0;
        _lblReminderEmpty.Visible = empty;
        if (empty) _lblReminderEmpty.BringToFront();
    }

    private void SelectReminderInList(int index)
    {
        if (index < 0 || index >= _lstReminders.Items.Count) return;

        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            _lstReminders.SelectedIndex = index;
            _lstReminders.Invalidate();
        }
        finally
        {
            _loadingReminder = previous;
        }
    }

    private void ClearReminderSelection()
    {
        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            _lstReminders.ClearSelected();
            _lstReminders.Invalidate();
        }
        finally
        {
            _loadingReminder = previous;
        }
    }

    private void ReloadEditorFromSelection()
    {
        int index = _lstReminders.SelectedIndex;
        Reminder? selected = index >= 0 && index < _store.Reminders.Count ? _store.Reminders[index] : null;
        LoadReminderIntoEditor(selected);
    }

    private void OnReminderDrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _store.Reminders.Count) return;
        var reminder = _store.Reminders[e.Index];
        bool selected = (e.State & DrawItemState.Selected) != 0;

        var background = selected ? ReminderSelectedRowBrush : ReminderRowBrush;
        e.Graphics.FillRectangle(background, e.Bounds);

        int x = e.Bounds.X + 10;
        int width = Math.Max(10, e.Bounds.Width - 20);
        var titleRect = new Rectangle(x, e.Bounds.Y + 4, Math.Max(10, width - 96), 20);
        var subRect = new Rectangle(x, e.Bounds.Y + 23, width, 18);
        var nextRect = new Rectangle(e.Bounds.Right - 100, e.Bounds.Y + 6, 90, 18);

        string title = (reminder.Enabled ? string.Empty : Strings.Get("DrawItem_Passive")) +
                       (string.IsNullOrWhiteSpace(reminder.Title) ? Strings.Get("DrawItem_NoTitle") : reminder.Title);
        TextRenderer.DrawText(e.Graphics, title, ReminderTitleFont, titleRect,
            reminder.Enabled ? InkColor : MutedColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        DateTime? next = reminder.Enabled ? ReminderSchedule.GetNextTrigger(reminder, DateTime.Now) : null;
        string nextText = !reminder.Enabled ? Strings.Get("DrawItem_PassiveStatus") : next.HasValue ? FormatNextTrigger(next.Value) : "—";
        TextRenderer.DrawText(e.Graphics, nextText, ReminderSubFont, nextRect,
            selected ? Color.FromArgb(0, 88, 168) : AccentColor,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        string description = DescribeSchedule(reminder);
        if (reminder.SnoozeUntil.HasValue)
            description += Strings.Get("DrawItem_SnoozedUntil", reminder.SnoozeUntil.Value.ToString("HH:mm"));
        TextRenderer.DrawText(e.Graphics, description, ReminderSubFont, subRect, MutedColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        e.Graphics.DrawLine(ReminderDividerPen, e.Bounds.Left + 8, e.Bounds.Bottom - 1, e.Bounds.Right - 8, e.Bounds.Bottom - 1);
    }

    private static string DescribeSchedule(Reminder reminder)
    {
        switch (reminder.Kind)
        {
            case ScheduleKind.OneTime:
                return reminder.OneTimeAt.HasValue
                    ? Strings.Get("Schedule_OneTimeWithDate", reminder.OneTimeAt.Value.ToString("dd.MM.yyyy HH:mm")) + (reminder.Completed ? Strings.Get("Schedule_Completed") : string.Empty)
                    : Strings.Get("Schedule_OneTimeNoDate");

            case ScheduleKind.Daily:
                var times = string.Join(", ", ReminderSchedule.GetTimes(reminder).Select(ReminderSchedule.FormatTime));
                return $"{DescribeDays(reminder.Days)} · {times}";

            default:
                string interval = reminder.IntervalMinutes >= 60 && reminder.IntervalMinutes % 60 == 0
                    ? Strings.Get("Schedule_EveryIntervalHour", reminder.IntervalMinutes / 60)
                    : Strings.Get("Schedule_EveryIntervalMinute", reminder.IntervalMinutes);
                if (reminder.UseActiveHours)
                    interval += $" ({reminder.ActiveFrom}–{reminder.ActiveTo})";
                return interval;
        }
    }

    private static string DescribeDays(List<DayOfWeek>? days)
    {
        if (days == null || days.Count == 0 || days.Distinct().Count() == 7) return Strings.Get("Schedule_EveryDay");

        var set = new HashSet<DayOfWeek>(days);
        if (set.SetEquals(new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday }))
            return Strings.Get("Schedule_Weekdays");
        if (set.SetEquals(new[] { DayOfWeek.Saturday, DayOfWeek.Sunday }))
            return Strings.Get("Schedule_Weekend");

        var names = new List<string>();
        for (int i = 0; i < ReminderDayOrder.Length; i++)
        {
            if (set.Contains(ReminderDayOrder[i]))
                names.Add(GetReminderDayShortName(i));
        }
        return string.Join(", ", names);
    }

    private static string FormatNextTrigger(DateTime trigger)
    {
        var now = DateTime.Now;
        if (trigger <= now) return Strings.Get("DrawItem_Now");
        if (trigger.Date == now.Date) return trigger.ToString("HH:mm");
        if (trigger.Date == now.Date.AddDays(1)) return Strings.Get("DrawItem_Tomorrow", trigger.ToString("HH:mm"));
        if (trigger.Date == now.Date.AddDays(-1)) return Strings.Get("DrawItem_Yesterday", trigger.ToString("HH:mm"));
        if ((trigger - now).TotalDays < 7)
        {
            int index = Array.IndexOf(ReminderDayOrder, trigger.DayOfWeek);
            string dayName = index >= 0 ? GetReminderDayShortName(index) : trigger.DayOfWeek.ToString();
            return $"{dayName} {trigger:HH:mm}";
        }
        return trigger.ToString("dd.MM HH:mm");
    }
}
