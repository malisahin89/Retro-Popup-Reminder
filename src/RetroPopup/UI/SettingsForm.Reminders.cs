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
        "RemKind_Chained",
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
            RowCount = 4,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        listRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        listRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        listRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        listRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        listRows.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        _remListRows = listRows;

        var filterBar = BuildFilterBar();
        filterBar.Dock = DockStyle.Fill;
        filterBar.Visible = false;
        _remFilterBar = filterBar;
        listRows.Controls.Add(filterBar, 0, 0);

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
            SelectionMode = SelectionMode.MultiExtended,
            Font = new Font("Segoe UI", 9f),
            BackColor = Color.FromArgb(249, 250, 252),
            ForeColor = InkColor,
        };
        _lstReminders.DrawItem += OnReminderDrawItem;
        _lstReminders.SelectedIndexChanged += (_, _) =>
        {
            if (_loadingReminder) return;
            if (_lstReminders.SelectedIndices.Count > 1 && !_remMoreOpen) SetRemindersMore(true);
            Reminder? selected = GetReminderAtListIndex(_lstReminders.SelectedIndex);
            // Çoklu seçim işlemleri aynı hatırlatıcıda kalıyorsa düzenleyiciyi sıfırlama.
            if (selected != null && ReferenceEquals(selected, _editingReminder)) return;
            if (!ConfirmDiscardEditorChanges())
            {
                RestoreListSelectionToEditing();
                return;
            }
            if (selected != null)
            {
                int index = _visibleReminders.IndexOf(selected);
                if (index >= 0 && index != _lstReminders.SelectedIndex) SelectReminderInList(index);
            }
            LoadReminderIntoEditor(selected);
        };

        _lstReminders.DoubleClick += (_, _) =>
        {
            if (_lstReminders.SelectedIndices.Count == 1 && GetReminderAtListIndex(_lstReminders.SelectedIndex) != null)
                ShowReminderEditor();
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
        listRows.Controls.Add(listHost, 0, 1);

        _btnReminderNew = MakeSmallButton(Strings.Get("BtnRemNew"), 70);
        _btnReminderNew.Click += (_, _) =>
        {
            if (!ConfirmDiscardEditorChanges()) return;
            ClearReminderSelection();
            LoadReminderIntoEditor(null);
            ShowReminderEditor();
        };
        _btnReminderEdit = MakeSmallButton(Strings.Get("Btn_RemEdit"), 80);
        _btnReminderEdit.Click += (_, _) =>
        {
            if (GetReminderAtListIndex(_lstReminders.SelectedIndex) != null) ShowReminderEditor();
        };
        _btnReminderMore = MakeSmallButton(Strings.Get("Btn_ListMore"), 200);
        _btnReminderMore.Click += (_, _) => SetRemindersMore(!_remMoreOpen);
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
        foreach (var button in new[] { _btnReminderNew, _btnReminderEdit, _btnReminderDelete, _btnReminderTest, _btnReminderMore })
        {
            button.Margin = new Padding(0, 4, 8, 0);
            listButtons.Controls.Add(button);
        }
        listRows.Controls.Add(listButtons, 0, 2);

        var bulkBar = BuildBulkBar();
        bulkBar.Visible = false;
        _remBulkBar = bulkBar;
        listRows.Controls.Add(bulkBar, 0, 3);

        var listCard = MakeCard(Strings.Get("Card_RemindersTitle"),
            Strings.Get("Card_RemindersSubtitleSimple"),
            listRows, 190 + 40);
        _remListCard = listCard;
        // --- Düzenleyici kartı (sekmeli) ---
        _remTabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5f),
            Padding = new Point(14, 5),
        };
        _remTabs.TabPages.Add(BuildReminderContentTab());
        _remTabs.TabPages.Add(BuildReminderTimingTab());
        _remTabs.TabPages.Add(BuildReminderAppearanceTab());
        _remTabs.TabPages.Add(BuildReminderSnoozeTab());

        _btnReminderSave = MakeSmallButton(Strings.Get("BtnRemSave"), 92);
        _btnReminderSave.FillColor = AccentColor;
        _btnReminderSave.HoverFillColor = Color.FromArgb(0, 104, 190);
        _btnReminderSave.BorderColor = Color.Transparent;
        _btnReminderSave.TextColor = Color.White;
        _btnReminderSave.Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        _btnReminderSave.Click += (_, _) => SaveReminderFromEditor();

        _btnReminderClose = MakeSmallButton(Strings.Get("Btn_RemClose"), 78);
        _btnReminderClose.Click += (_, _) =>
        {
            if (ConfirmDiscardEditorChanges()) HideReminderEditor();
        };

        _btnReminderRevert = MakeSmallButton(Strings.Get("BtnRemRevert"), 78);
        _btnReminderRevert.Click += (_, _) => ReloadEditorFromSelection();

        var editorButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        _btnReminderSave.Margin = new Padding(8, 4, 0, 0);
        _btnReminderRevert.Margin = new Padding(0, 4, 8, 0);
        _btnReminderClose.Margin = new Padding(0, 4, 0, 0);
        editorButtons.Controls.Add(_btnReminderSave);
        editorButtons.Controls.Add(_btnReminderRevert);
        editorButtons.Controls.Add(_btnReminderClose);

        _lblReminderStatus = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.5f),
            AutoSize = false,
            Padding = new Padding(4, 0, 0, 0),
        };

        var buttonRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = new Padding(0, 4, 0, 0),
        };
        buttonRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        buttonRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        buttonRow.Controls.Add(_lblReminderStatus, 0, 0);
        buttonRow.Controls.Add(editorButtons, 1, 0);

        var editorRoot = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        editorRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editorRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editorRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        editorRoot.Controls.Add(_remTabs, 0, 0);
        editorRoot.Controls.Add(buttonRow, 0, 1);

        _cardReminderEditor = MakeCard(Strings.Get("Card_RemEditorTitle"),
            Strings.Get("Card_RemEditorSubtitle"),
            editorRoot, EditorTabContentHeight);

        _cardReminderEditor.Visible = false;

        return MakeSection(listCard, _cardReminderEditor);
    }

    // ===== Gizli gelişmiş düzenleyici, katlanan çubuklar =====

    private RoundedButton _btnReminderEdit = null!, _btnReminderMore = null!, _btnReminderClose = null!;
    private TableLayoutPanel _remListRows = null!;
    private Control _remFilterBar = null!, _remBulkBar = null!;
    private CardPanel _remListCard = null!;
    private bool _remMoreOpen;

    private void ShowReminderEditor()
    {
        _cardReminderEditor.Visible = true;
        if (_cardReminderEditor.Parent?.Parent is ScrollableControl scroll)
            scroll.ScrollControlIntoView(_cardReminderEditor);
    }

    private void HideReminderEditor() => _cardReminderEditor.Visible = false;

    private void SetRemindersMore(bool open)
    {
        if (_remListRows == null || open == _remMoreOpen) return;
        _remMoreOpen = open;
        _remListRows.SuspendLayout();
        _remListRows.RowStyles[0].Height = open ? 66 : 0;
        _remListRows.RowStyles[3].Height = open ? 42 : 0;
        _remFilterBar.Visible = open;
        _remBulkBar.Visible = open;
        _remListCard.Height += open ? 108 : -108;
        _btnReminderMore.Text = Strings.Get(open ? "Btn_ListLess" : "Btn_ListMore");
        _remListRows.ResumeLayout(true);
    }

    private void InitializeRemindersUi()
    {
        RefreshFilterBar();
        RefreshReminderList(null);
        if (_visibleReminders.Count > 0)
        {
            SelectReminderInList(0);
            LoadReminderIntoEditor(_visibleReminders[0]);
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
            _visibleReminders.Clear();

            var reminders = BuildFilteredReminders();
            _lstReminders.ItemHeight = _groupByTag ? 58 : 46;
            int selectIndex = -1;
            for (int i = 0; i < reminders.Count; i++)
            {
                var reminder = reminders[i];
                _visibleReminders.Add(reminder);
                _lstReminders.Items.Add(reminder);
                if (selectId.HasValue && selectId.Value != Guid.Empty && reminder.Id == selectId.Value)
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

    private void RestoreListSelectionToEditing()
    {
        int index = _editingReminder == null ? -1 : _visibleReminders.IndexOf(_editingReminder);
        if (index >= 0) SelectReminderInList(index);
        else ClearReminderSelection();
    }

    private void ReloadEditorFromSelection()
    {
        Reminder? selected = GetReminderAtListIndex(_lstReminders.SelectedIndex);
        LoadReminderIntoEditor(selected);
    }

    private void OnReminderDrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _visibleReminders.Count) return;
        var reminder = _visibleReminders[e.Index];
        bool selected = (e.State & DrawItemState.Selected) != 0;

        var background = selected ? ReminderSelectedRowBrush : ReminderRowBrush;
        e.Graphics.FillRectangle(background, e.Bounds);

        int headerHeight = 0;
        if (_groupByTag)
        {
            headerHeight = 16;
            if (_reminderGroupHeaders.TryGetValue(reminder.Id, out Tag? headerTag))
            {
                string headerText = headerTag == null
                    ? Strings.Get("Filter_Untagged")
                    : headerTag.Name;
                Color headerColor = headerTag == null
                    ? MutedColor
                    : Rendering.PopupRenderer.ParseColor(headerTag.Color, AccentColor);
                var headerRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 1, e.Bounds.Width - 20, headerHeight);
                using var dotBrush = new SolidBrush(headerColor);
                e.Graphics.FillEllipse(dotBrush, e.Bounds.X + 10, e.Bounds.Y + 5, 7, 7);
                TextRenderer.DrawText(e.Graphics, headerText, ReminderSubFont,
                    new Rectangle(headerRect.X + 12, headerRect.Y, headerRect.Width - 12, headerRect.Height),
                    headerColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            }
        }

        int contentTop = e.Bounds.Y + headerHeight;
        int contentHeight = e.Bounds.Height - headerHeight;
        int x = e.Bounds.X + 10;
        int width = Math.Max(10, e.Bounds.Width - 20);
        var tags = TagService.TagsFor(_store, reminder);
        int markerWidth = Math.Min(60, tags.Count * 14);
        var titleRect = new Rectangle(x, contentTop + 4, Math.Max(10, width - 96 - markerWidth), 20);
        var subRect = new Rectangle(x, contentTop + 23, width, 18);
        var nextRect = new Rectangle(e.Bounds.Right - 100, contentTop + 6, 90, 18);

        string title = (reminder.Enabled ? string.Empty : Strings.Get("DrawItem_Passive")) +
                       (string.IsNullOrWhiteSpace(reminder.Title) ? Strings.Get("DrawItem_NoTitle") : reminder.Title);
        TextRenderer.DrawText(e.Graphics, title, ReminderTitleFont, titleRect,
            reminder.Enabled ? InkColor : MutedColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        if (tags.Count > 0)
        {
            int markerX = Math.Max(x + 20, e.Bounds.Right - 104 - markerWidth);
            int markerY = contentTop + 8;
            int maxMarkers = Math.Min(tags.Count, 4);
            for (int i = 0; i < maxMarkers; i++)
            {
                Color markerColor = Rendering.PopupRenderer.ParseColor(tags[i].Color, AccentColor);
                using var markerBrush = new SolidBrush(markerColor);
                e.Graphics.FillEllipse(markerBrush, markerX + i * 14, markerY, 10, 10);
                if (!string.IsNullOrWhiteSpace(tags[i].Icon))
                {
                    string glyph = tags[i].Icon.Trim();
                    var glyphRect = new Rectangle(markerX + i * 14, markerY, 10, 10);
                    using var glyphFont = new Font("Segoe UI", 6.5f, FontStyle.Bold);
                    TextRenderer.DrawText(e.Graphics, glyph.Substring(0, 1).ToUpperInvariant(), glyphFont, glyphRect,
                        Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
            }
        }

        DateTime? next = reminder.Enabled ? ReminderSchedule.GetNextTrigger(reminder, DateTime.Now) : null;
        string nextText = !reminder.Enabled ? Strings.Get("DrawItem_PassiveStatus") : next.HasValue ? FormatNextTrigger(next.Value) : "-";
        TextRenderer.DrawText(e.Graphics, nextText, ReminderSubFont, nextRect,
            selected ? Color.FromArgb(0, 88, 168) : AccentColor,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        string description = DescribeSchedule(reminder);
        if (reminder.SnoozeUntil.HasValue)
            description += Strings.Get("DrawItem_SnoozedUntil", FormatClock(reminder.SnoozeUntil.Value, DateTime.Now));
        TextRenderer.DrawText(e.Graphics, description, ReminderSubFont, subRect, MutedColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        e.Graphics.DrawLine(ReminderDividerPen, e.Bounds.Left + 8, e.Bounds.Bottom - 1, e.Bounds.Right - 8, e.Bounds.Bottom - 1);
    }

    private string DescribeSchedule(Reminder reminder)
    {
        switch (reminder.Kind)
        {
            case ScheduleKind.OneTime:
                return reminder.OneTimeAt.HasValue
                    ? Strings.Get("Schedule_OneTimeWithDate",
                          reminder.OneTimeAt.Value.Second != 0
                              ? reminder.OneTimeAt.Value.ToString("G")
                              : reminder.OneTimeAt.Value.ToString("g")) +
                      (reminder.Completed ? Strings.Get("Schedule_Completed") : string.Empty)
                    : Strings.Get("Schedule_OneTimeNoDate");

            case ScheduleKind.Daily:
                var times = string.Join(", ", ReminderSchedule.GetTimes(reminder).Select(ReminderSchedule.FormatTime));
                return $"{DescribeDays(reminder.Days)} · {times}";

            case ScheduleKind.Chained:
                int sourceCount = reminder.Sources?.Count ?? 0;
                string chain = Strings.Get("Schedule_ChainedSummary", sourceCount,
                    DurationFormat.FormatDuration(Math.Max(0, reminder.DelaySeconds)));
                if (reminder.PendingTriggers != null && reminder.PendingTriggers.Count > 0)
                    chain += " · " + Strings.Get("Schedule_PendingCount", reminder.PendingTriggers.Count);
                if (sourceCount == 0 || (reminder.Sources ?? new List<Guid>()).Any(id => _store.Reminders.All(r => r.Id != id)))
                    chain += Strings.Get("Schedule_SourceMissingWarning");
                else if ((reminder.Sources ?? new List<Guid>()).Any(id => _store.Reminders.FirstOrDefault(r => r.Id == id)?.Enabled == false))
                    chain += Strings.Get("Schedule_SourceDisabledWarning");
                return chain;

            default:
                int intervalSeconds = ReminderSchedule.GetIntervalSeconds(reminder);
                string interval;
                if (intervalSeconds >= 3600 && intervalSeconds % 3600 == 0)
                    interval = Strings.Get("Schedule_EveryIntervalHour", intervalSeconds / 3600);
                else if (intervalSeconds >= 60 && intervalSeconds % 60 == 0)
                    interval = Strings.Get("Schedule_EveryIntervalMinute", intervalSeconds / 60);
                else
                    interval = Strings.Get("Schedule_EveryIntervalSecond", intervalSeconds);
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

    private static string FormatClock(DateTime value, DateTime now)
    {
        bool withSeconds = value.Second != 0 || (value > now && (value - now).TotalSeconds < 60);
        return withSeconds ? value.ToString("HH:mm:ss") : value.ToString("HH:mm");
    }

    private static string FormatNextTrigger(DateTime trigger)
    {
        var now = DateTime.Now;
        if (trigger <= now) return Strings.Get("DrawItem_Now");
        string clock = FormatClock(trigger, now);
        if (trigger.Date == now.Date) return clock;
        if (trigger.Date == now.Date.AddDays(1)) return Strings.Get("DrawItem_Tomorrow", clock);
        if (trigger.Date == now.Date.AddDays(-1)) return Strings.Get("DrawItem_Yesterday", clock);
        if ((trigger - now).TotalDays < 7)
        {
            int index = Array.IndexOf(ReminderDayOrder, trigger.DayOfWeek);
            string dayName = index >= 0 ? GetReminderDayShortName(index) : trigger.DayOfWeek.ToString();
            return $"{dayName} {clock}";
        }
        return trigger.Second != 0 ? trigger.ToString("G") : trigger.ToString("g");
    }
}
