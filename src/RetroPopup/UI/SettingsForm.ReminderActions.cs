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
    private const int MinRecommendedIntervalSeconds = 10;

    private void SaveReminderFromEditor()
    {
        string title = _txtRemTitle.Text.Trim();
        if (title.Length == 0) title = Strings.Get("DefaultReminderTitle");

        int kindIndex = Math.Clamp(_cmbRemKind.SelectedIndex, 0, ReminderKindLabelKeys.Length - 1);
        var kind = (ScheduleKind)kindIndex;

        DateTime? oneTimeAt = null;
        var times = new List<string>();
        var days = new List<DayOfWeek>();
        int intervalSeconds = 3600;
        bool useActiveHours = false;
        string activeFrom = "09:00";
        string activeTo = "18:00";
        var chainSources = new List<Guid>();
        var sourceRule = ChainSourceRule.Any;
        int delaySeconds = 0;
        var countFrom = ChainCountFrom.Opened;
        bool countAutoDismiss = true;

        switch (kind)
        {
            case ScheduleKind.OneTime:
                if (_dtpRemDate == null || _dtpRemTime == null) return;
                DateTime date = _dtpRemDate.Value.Date;
                DateTime time = _dtpRemTime.Value;
                oneTimeAt = new DateTime(date.Year, date.Month, date.Day,
                    time.Hour, time.Minute, time.Second);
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

            case ScheduleKind.Interval:
                int value = (int)(_numRemInterval?.Value ?? 30);
                int unit = _cmbRemUnit?.SelectedIndex ?? 0;
                long seconds = (long)value * UnitMultiplier(unit);
                intervalSeconds = (int)Math.Clamp(seconds, 1, ReminderSchedule.MaxIntervalSeconds);
                if (intervalSeconds < MinRecommendedIntervalSeconds &&
                    MessageBox.Show(this, Strings.Get("MsgBox_ShortIntervalBody", intervalSeconds),
                        Strings.Get("MsgBox_ShortIntervalTitle"), MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
                useActiveHours = _chkRemActiveHours?.Checked == true;
                if (_dtpRemFrom != null)
                    activeFrom = ReminderSchedule.FormatTime(_dtpRemFrom.Value.TimeOfDay);
                if (_dtpRemTo != null)
                    activeTo = ReminderSchedule.FormatTime(_dtpRemTo.Value.TimeOfDay);
                break;

            default: // Chained
                if (_clbRemSources != null)
                {
                    for (int i = 0; i < _clbRemSources.Items.Count && i < _sourceChoices.Count; i++)
                    {
                        if (_clbRemSources.GetItemChecked(i))
                            chainSources.Add(_sourceChoices[i].Id);
                    }
                }
                if (chainSources.Count == 0)
                {
                    MessageBox.Show(this, Strings.Get("MsgBox_MissingSourcesBody"),
                        Strings.Get("MsgBox_MissingSourcesTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Guid candidateId = _editingReminder?.Id ?? Guid.NewGuid();
                if (chainSources.Contains(candidateId) ||
                    ChainEngine.WouldCreateCycle(_store.Reminders, candidateId, chainSources))
                {
                    MessageBox.Show(this, Strings.Get("MsgBox_CycleBody"),
                        Strings.Get("MsgBox_CycleTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int delayValue = (int)(_numRemDelay?.Value ?? 0);
                int delayUnit = _cmbRemDelayUnit?.SelectedIndex ?? 0;
                long delaySecondsLong = (long)delayValue * UnitMultiplier(delayUnit);
                delaySeconds = (int)Math.Clamp(delaySecondsLong, 0, ReminderSchedule.MaxDelaySeconds);
                sourceRule = (ChainSourceRule)Math.Clamp(_cmbRemSourceRule?.SelectedIndex ?? 0, 0, 1);
                countFrom = (ChainCountFrom)Math.Clamp(_cmbRemCountFrom?.SelectedIndex ?? 0, 0, 3);
                countAutoDismiss = _chkRemCountAutoDismiss?.Checked ?? true;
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
                Anchor = ReminderSchedule.AlignAnchor(now, intervalSeconds),
            };
            _store.Reminders.Add(reminder);
        }

        var target = reminder!;
        string oldSignature = isNew ? string.Empty : ScheduleSignature(target);
        string newSignature = ScheduleSignature(kind, oneTimeAt, times, days, intervalSeconds,
            useActiveHours, activeFrom, activeTo, chainSources, sourceRule, delaySeconds,
            countFrom, countAutoDismiss);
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
        target.IntervalSeconds = intervalSeconds;
        target.IntervalMinutes = intervalSeconds % 60 == 0 ? intervalSeconds / 60 : 0;
        target.UseActiveHours = useActiveHours;
        target.ActiveFrom = activeFrom;
        target.ActiveTo = activeTo;

        if (kind == ScheduleKind.Chained)
        {
            target.Sources = chainSources.Distinct().ToList();
            target.SourceRule = sourceRule;
            target.DelaySeconds = delaySeconds;
            target.CountFrom = countFrom;
            target.CountAutoDismiss = countAutoDismiss;
        }
        else
        {
            target.Sources = new List<Guid>();
            target.SatisfiedSources = new Dictionary<Guid, DateTime>();
            target.PendingTriggers = new List<PendingTrigger>();
            target.DelaySeconds = 0;
            target.SourceRule = ChainSourceRule.Any;
            target.CountFrom = ChainCountFrom.Opened;
            target.CountAutoDismiss = true;
        }

        if (scheduleChanged)
        {
            target.LastTriggeredAt = now;
            target.SnoozeUntil = null;
            target.Completed = false;
            if (kind == ScheduleKind.Interval)
                target.Anchor = ReminderSchedule.AlignAnchor(now, intervalSeconds);
            if (kind == ScheduleKind.Chained)
            {
                target.PendingTriggers.Clear();
                target.SatisfiedSources.Clear();
            }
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

    private List<Reminder> GetTransitiveDependents(Guid sourceId)
    {
        var result = new List<Reminder>();
        var seen = new HashSet<Guid>();
        var queue = new Queue<Guid>();
        queue.Enqueue(sourceId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var r in _store.Reminders)
            {
                if (r.Id == current || !seen.Add(r.Id)) continue;
                if (r.Sources != null && r.Sources.Contains(current))
                {
                    result.Add(r);
                    queue.Enqueue(r.Id);
                }
            }
        }
        return result;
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
        var dependents = GetTransitiveDependents(reminder.Id);
        var directDependents = dependents
            .Where(d => d.Sources != null && d.Sources.Contains(reminder.Id))
            .ToList();
        Reminder? reviewAfterConvert = null;

        if (dependents.Count == 0)
        {
            var answer = MessageBox.Show(this, Strings.Get("MsgBox_DeleteBody", name),
                Strings.Get("MsgBox_DeleteTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;
        }
        else
        {
            int choice = ChoiceDialog.Show(this, Strings.Get("MsgBox_DeleteDependentsTitle"),
                Strings.Get("MsgBox_DeleteDependentsBody", name, dependents.Count),
                Strings.Get("BtnDeleteDependents"),
                Strings.Get("BtnDisableDependents"),
                Strings.Get("BtnConvertDependents"));
            if (choice < 0) return;

            if (choice == 0)
            {
                foreach (var dep in dependents) _store.Reminders.Remove(dep);
            }
            else if (choice == 1)
            {
                // Yalnızca doğrudan bağımlılar etkilenir; alt zincir kendi kaynağına bağlı kalır.
                foreach (var dep in directDependents)
                {
                    dep.Enabled = false;
                    dep.Sources?.Remove(reminder.Id);
                    dep.SatisfiedSources?.Remove(reminder.Id);
                    if (dep.Sources == null || dep.Sources.Count == 0)
                    {
                        dep.PendingTriggers?.Clear();
                        dep.SatisfiedSources?.Clear();
                    }
                }
            }
            else
            {
                var now = DateTime.Now;
                foreach (var dep in directDependents)
                {
                    DateTime target = dep.PendingTriggers is { Count: > 0 }
                        ? dep.PendingTriggers.Min(p => p.DueAt)
                        : now.AddSeconds(Math.Max(0, dep.DelaySeconds));
                    dep.Kind = ScheduleKind.OneTime;
                    dep.OneTimeAt = target;
                    dep.Completed = false;
                    dep.Anchor = null;
                    dep.Sources = new List<Guid>();
                    dep.SatisfiedSources = new Dictionary<Guid, DateTime>();
                    dep.PendingTriggers = new List<PendingTrigger>();
                    dep.DelaySeconds = 0;
                    dep.SourceRule = ChainSourceRule.Any;
                    dep.CountFrom = ChainCountFrom.Opened;
                    dep.CountAutoDismiss = true;
                    dep.LastTriggeredAt = now;
                    dep.SnoozeUntil = null;
                    reviewAfterConvert ??= dep;
                }
            }
        }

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

        if (reviewAfterConvert != null)
        {
            int reviewIndex = _visibleReminders.IndexOf(reviewAfterConvert);
            if (reviewIndex >= 0)
            {
                SelectReminderInList(reviewIndex);
                LoadReminderIntoEditor(reviewAfterConvert);
            }
            MessageBox.Show(this, Strings.Get("Msg_ConvertedDependentsBody", directDependents.Count),
                Strings.Get("Msg_ConvertedDependentsTitle"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else if (_visibleReminders.Count > 0)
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
            ReminderSchedule.GetIntervalSeconds(reminder), reminder.UseActiveHours,
            reminder.ActiveFrom, reminder.ActiveTo, reminder.Sources, reminder.SourceRule,
            reminder.DelaySeconds, reminder.CountFrom, reminder.CountAutoDismiss);

    private static string ScheduleSignature(ScheduleKind kind, DateTime? oneTimeAt, List<string> times,
        List<DayOfWeek> days, int intervalSeconds, bool useActiveHours, string activeFrom, string activeTo,
        IEnumerable<Guid> sources, ChainSourceRule sourceRule, int delaySeconds,
        ChainCountFrom countFrom, bool countAutoDismiss)
    {
        return kind switch
        {
            ScheduleKind.OneTime => $"O|{oneTimeAt:yyyyMMddHHmmss}",
            ScheduleKind.Daily => $"D|{string.Join(",", times)}|{string.Join(",", days.OrderBy(d => (int)d))}",
            ScheduleKind.Interval => $"I|{intervalSeconds}|{useActiveHours}|{(useActiveHours ? activeFrom + "-" + activeTo : string.Empty)}",
            _ => $"C|{string.Join(",", sources.OrderBy(s => s))}|{sourceRule}|{delaySeconds}|{countFrom}|{countAutoDismiss}",
        };
    }
}
