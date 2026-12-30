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
    private void SaveReminderFromEditor()
    {
        string title = _txtRemTitle.Text.Trim();
        if (title.Length == 0) title = Strings.Get("DefaultReminderTitle");

        var kind = (ScheduleKind)Math.Max(0, Math.Min(2, _cmbRemKind.SelectedIndex));

        DateTime? oneTimeAt = null;
        var times = new List<string>();
        var days = new List<DayOfWeek>();
        int intervalMinutes = 60;
        bool useActiveHours = false;
        string activeFrom = "09:00";
        string activeTo = "18:00";

        switch (kind)
        {
            case ScheduleKind.OneTime:
                if (_dtpRemDate == null || _dtpRemTime == null) return;
                DateTime date = _dtpRemDate.Value.Date;
                TimeSpan time = _dtpRemTime.Value.TimeOfDay;
                oneTimeAt = new DateTime(date.Year, date.Month, date.Day, time.Hours, time.Minutes, 0);
                if (oneTimeAt.Value <= DateTime.Now)
                {
                    var answer = MessageBox.Show(this,
                        Strings.Get("MsgBox_PastTimeBody"),
                        Strings.Get("MsgBox_PastTimeTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (answer != DialogResult.Yes) return;
                }
                break;

            case ScheduleKind.Daily:
                string rawTimes = (_txtRemTimes?.Text ?? string.Empty).Trim();
                var parsedTimes = new List<TimeSpan>();
                foreach (var part in rawTimes.Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!ReminderSchedule.TryParseTimeOfDay(part, out var parsed))
                    {
                        MessageBox.Show(this, Strings.Get("MsgBox_InvalidTimeBody", part),
                            Strings.Get("MsgBox_InvalidTimeTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!parsedTimes.Contains(parsed)) parsedTimes.Add(parsed);
                }
                if (parsedTimes.Count == 0)
                {
                    MessageBox.Show(this, Strings.Get("MsgBox_MissingTimeBody"),
                        Strings.Get("MsgBox_MissingTimeTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                parsedTimes.Sort();
                times = parsedTimes.Select(ReminderSchedule.FormatTime).ToList();

                for (int i = 0; i < ReminderDayOrder.Length; i++)
                {
                    if (_chkRemDays[i]?.Checked == true)
                        days.Add(ReminderDayOrder[i]);
                }
                if (days.Count == 0)
                {
                    MessageBox.Show(this, Strings.Get("MsgBox_MissingDaysBody"),
                        Strings.Get("MsgBox_MissingDaysTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (days.Count == 7) days.Clear(); // Her gün = boş liste
                break;

            default:
                int value = (int)(_numRemInterval?.Value ?? 30);
                bool inHours = (_cmbRemUnit?.SelectedIndex ?? 0) == 1;
                intervalMinutes = Math.Max(1, inHours ? value * 60 : value);
                useActiveHours = _chkRemActiveHours?.Checked == true;
                if (_dtpRemFrom != null)
                    activeFrom = $"{_dtpRemFrom.Value.Hour:00}:{_dtpRemFrom.Value.Minute:00}";
                if (_dtpRemTo != null)
                    activeTo = $"{_dtpRemTo.Value.Hour:00}:{_dtpRemTo.Value.Minute:00}";
                break;
        }

        if (!TryReadSnoozeSettings(out var snoozeSettings, out var snoozeError))
        {
            MessageBox.Show(this, snoozeError ?? Strings.Get("MsgBox_SnoozeInvalidBody"),
                Strings.Get("MsgBox_SnoozeInvalidTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var editorActions = CloneEditorActions();
        foreach (var action in editorActions)
        {
            action.Label = (action.Label ?? string.Empty).Trim();
            action.Target = (action.Target ?? string.Empty).Trim();
            action.Arguments = (action.Arguments ?? string.Empty).Trim();
            action.AccentColor = (action.AccentColor ?? string.Empty).Trim();
            action.Icon = (action.Icon ?? string.Empty).Trim();
            if (action.SnoozeSeconds <= 0) action.SnoozeSeconds = 300;
        }
        var editorTagIds = GetEditorTagIds();

        var now = DateTime.Now;
        var reminder = _editingReminder;
        bool isNew = reminder == null;
        if (isNew)
        {
            reminder = new Reminder
            {
                Id = Guid.NewGuid(),
                LastTriggeredAt = now,
                Anchor = ReminderSchedule.TruncateToMinute(now),
            };
            _store.Reminders.Add(reminder);
        }

        var target = reminder!;
        string oldSignature = isNew ? string.Empty : ScheduleSignature(target);
        string newSignature = ScheduleSignature(kind, oneTimeAt, times, days, intervalMinutes, useActiveHours, activeFrom, activeTo);
        bool scheduleChanged = isNew || oldSignature != newSignature;
        bool wasEnabled = !isNew && target.Enabled;

        target.Title = title;
        target.Name = _txtRemName.Text.Trim();
        target.Message = _txtRemMessage.Text.Trim();
        target.ButtonText = _txtRemButton.Text.Trim();
        if (target.ButtonText.Length == 0) target.ButtonText = Strings.Get("DefaultButtonText");
        target.ActionUrl = _txtRemAction.Text.Trim();
        if (editorActions.Count > 0)
        {
            var firstAction = editorActions[0];
            target.ButtonText = string.IsNullOrWhiteSpace(firstAction.Label)
                ? Strings.Get("DefaultButtonText")
                : firstAction.Label.Trim();
            target.ActionUrl = firstAction.Kind == ReminderActionKind.Url
                ? firstAction.Target.Trim()
                : string.Empty;
        }
        target.Actions = editorActions;
        target.Snooze = snoozeSettings;
        target.TagIds = editorTagIds;
        target.Enabled = _chkRemEnabled.Checked;
        target.PresetId = _remPresetId;
        target.AppearanceOverride = _remOverride?.HasLocalOverrides() == true ? _remOverride.Clone() : null;
        target.UseGlobalColorsWithTheme = _remUseGlobalColors;

        target.Kind = kind;
        target.OneTimeAt = oneTimeAt;
        target.Times = times;
        target.Days = days;
        target.IntervalMinutes = intervalMinutes;
        target.UseActiveHours = useActiveHours;
        target.ActiveFrom = activeFrom;
        target.ActiveTo = activeTo;

        if (scheduleChanged)
        {
            target.LastTriggeredAt = now;
            target.SnoozeUntil = null;
            target.Completed = false;
            if (kind == ScheduleKind.Interval) target.Anchor = ReminderSchedule.TruncateToMinute(now);
        }

        if (!wasEnabled && target.Enabled)
        {
            // Pasifken kaçırılan tekrarlayan tetiklemeleri toplu göstermemek için.
            target.LastTriggeredAt = now;
            if (target.SnoozeUntil.HasValue && target.SnoozeUntil.Value <= now)
                target.SnoozeUntil = null;
        }

        _editingReminder = target;
        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            RefreshReminderList(target.Id);
        }
        finally
        {
            _loadingReminder = previous;
        }

        _cardReminderEditor.Title = Strings.Get("EditorTitleEdit");
        _cardReminderEditor.Invalidate();
        _lblReminderStatus.Text = Strings.Get("Status_Saved");
        RefreshActionList(syncLegacy: true);
        RefreshReminderAppearanceUi();
        MarkEditorClean();
        RemindersApplied?.Invoke();
        RefreshPreviewIfReminders();
        HideReminderEditor();
    }

    private void DeleteSelectedReminder()
    {
        if (_lstReminders.SelectedIndices.Count > 1)
        {
            BulkDeleteSelected();
            return;
        }

        int index = _lstReminders.SelectedIndex;
        var reminder = GetReminderAtListIndex(index);
        if (reminder == null) return;
        string name = string.IsNullOrWhiteSpace(reminder.Title) ? Strings.Get("MsgBox_DeleteNameThis") : $"\"{reminder.Title}\"";
        var answer = MessageBox.Show(this, Strings.Get("MsgBox_DeleteBody", name),
            Strings.Get("MsgBox_DeleteTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        _store.Reminders.Remove(reminder);

        bool previous = _loadingReminder;
        _loadingReminder = true;
        try
        {
            RefreshReminderList(null);
        }
        finally
        {
            _loadingReminder = previous;
        }

        if (_visibleReminders.Count > 0)
        {
            int nextIndex = Math.Min(index, _visibleReminders.Count - 1);
            SelectReminderInList(nextIndex);
            LoadReminderIntoEditor(_visibleReminders[nextIndex]);
        }
        else
        {
            ClearReminderSelection();
            LoadReminderIntoEditor(null);
        }

        RemindersApplied?.Invoke();
    }

    private void TestSelectedReminder()
    {
        // Düzenleyicideki güncel (henüz kaydedilmemiş olabilir) içerik test edilir;
        // böylece yeni bir hatırlatıcı da kaydedilmeden denenebilir.
        CollectValues();
        Reminder source = BuildEditorReminderDraft();
        var display = PopupConfigResolver.ResolveForDisplay(_config, source, _store, sample: true);

        using var popup = new Program.PopupForm(display.Config, resolved: display);
        popup.ShowDialog(this);
    }

    private static string ScheduleSignature(Reminder reminder) =>
        ScheduleSignature(reminder.Kind, reminder.OneTimeAt, reminder.Times, reminder.Days,
            reminder.IntervalMinutes, reminder.UseActiveHours, reminder.ActiveFrom, reminder.ActiveTo);

    private static string ScheduleSignature(ScheduleKind kind, DateTime? oneTimeAt, List<string> times,
        List<DayOfWeek> days, int intervalMinutes, bool useActiveHours, string activeFrom, string activeTo)
    {
        return kind switch
        {
            ScheduleKind.OneTime => $"O|{oneTimeAt:yyyyMMddHHmm}",
            ScheduleKind.Daily => $"D|{string.Join(",", times)}|{string.Join(",", days.OrderBy(d => (int)d))}",
            _ => $"I|{intervalMinutes}|{useActiveHours}|{(useActiveHours ? activeFrom + "-" + activeTo : string.Empty)}",
        };
    }
}
