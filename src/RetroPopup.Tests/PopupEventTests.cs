using System.Reflection;
using RetroPopup.Models;
using RetroPopup.Services;

namespace RetroPopup.Tests;

public class PopupEventTests
{
    private static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

    private static (List<string> Events, int Callbacks) InvokeTwice(ReminderActionKind kind)
    {
        var events = new List<string>();
        int callbacks = 0;
        Sta.Run(() =>
        {
            var action = new PopupActionItem { Kind = kind, Label = "x" };
            var config = new PopupConfig { PlaySound = false };
            var resolved = new ResolvedPopup { Config = config, Actions = { action } };
            using var popup = new Program.PopupForm(config, resolved: resolved, actionRequested: _ => callbacks++);
            popup.PopupActionInvoked += () => events.Add("action");
            popup.PopupClosed += () => events.Add("closed");

            var activate = typeof(Program.PopupForm).GetMethod("ActivateAction", Hidden)!;
            activate.Invoke(popup, new object[] { action, 0 });
            activate.Invoke(popup, new object[] { action, 0 });
        });
        return (events, callbacks);
    }

    [Theory]
    [InlineData(ReminderActionKind.Close)]
    [InlineData(ReminderActionKind.Url)]
    [InlineData(ReminderActionKind.CloseAll)]
    public void Action_RaisesClosedOnceEvenWhenDoubleClicked(ReminderActionKind kind)
    {
        var (events, callbacks) = InvokeTwice(kind);
        Assert.Equal(new[] { "action", "closed" }, events);
        Assert.Equal(1, callbacks);
    }

    [Fact]
    public void SnoozeAction_DoesNotCountAsClosed()
    {
        var (events, callbacks) = InvokeTwice(ReminderActionKind.Snooze);
        Assert.Equal(new[] { "action" }, events);
        Assert.Equal(1, callbacks);
    }

    [Fact]
    public void CloseButton_DoubleClickRaisesClosedOnce()
    {
        int closed = 0;
        Sta.Run(() =>
        {
            using var popup = new Program.PopupForm(new PopupConfig { PlaySound = false });
            popup.PopupClosed += () => closed++;
            var rect = (System.Drawing.Rectangle)typeof(Program.PopupForm).GetMethod("GetCloseRect", Hidden)!.Invoke(popup, null)!;
            var click = new MouseEventArgs(MouseButtons.Left, 1, rect.X + 2, rect.Y + 2, 0);
            var mouseUp = typeof(Control).GetMethod("OnMouseUp", Hidden)!;
            mouseUp.Invoke(popup, new object[] { click });
            mouseUp.Invoke(popup, new object[] { click });
        });
        Assert.Equal(1, closed);
    }

    private static Reminder SnoozeLimited(params ReminderAction[] actions) => new()
    {
        SnoozeCount = 1,
        Snooze = new SnoozeSettings { UseGlobal = false, ButtonCount = 1, DurationSeconds = 60, MaxCount = 1 },
        Actions = actions.ToList(),
    };

    [Fact]
    public void SnoozeAction_IsHiddenWhenLimitReached()
    {
        var reminder = SnoozeLimited(
            new ReminderAction { Kind = ReminderActionKind.Snooze, Label = "Later" },
            new ReminderAction { Kind = ReminderActionKind.Url, Label = "Open", Target = "https://example.com" });

        var blocked = PopupConfigResolver.ResolveForDisplay(new PopupConfig(), reminder, null);
        Assert.Equal(ReminderActionKind.Url, Assert.Single(blocked.Actions).Kind);

        reminder.SnoozeCount = 0;
        Assert.Equal(2, PopupConfigResolver.ResolveForDisplay(new PopupConfig(), reminder, null).Actions.Count);
    }

    [Fact]
    public void OnlySnoozeActions_FallBackToCloseWhenLimitReached()
    {
        var reminder = SnoozeLimited(new ReminderAction { Kind = ReminderActionKind.Snooze, Label = "Later" });
        var only = Assert.Single(PopupConfigResolver.ResolveForDisplay(new PopupConfig(), reminder, null).Actions);
        Assert.Equal(ReminderActionKind.Close, only.Kind);
        Assert.False(string.IsNullOrWhiteSpace(only.Label));
    }

    public static IEnumerable<object[]> DueReminders()
    {
        var now = DateTime.Now;
        var previous = now.AddHours(-1);
        yield return new object[] { new Reminder { Kind = ScheduleKind.OneTime, OneTimeAt = now.AddSeconds(-1), LastTriggeredAt = previous } };
        yield return new object[] { new Reminder { Kind = ScheduleKind.OneTime, Completed = true, SnoozeUntil = now.AddSeconds(-1), LastTriggeredAt = previous } };
        yield return new object[]
        {
            new Reminder
            {
                Kind = ScheduleKind.Chained, LastTriggeredAt = previous,
                PendingTriggers = { new PendingTrigger { DueAt = now.AddSeconds(-1), CreatedAt = now } },
            },
        };
    }

    [Theory]
    [MemberData(nameof(DueReminders))]
    public void Elapsed_UsesPreviousTriggerForScheduledSnoozedAndChained(Reminder reminder)
    {
        DateTime previous = reminder.LastTriggeredAt!.Value;
        reminder.Message = "{elapsed:short}";
        var store = new ReminderStore { Reminders = { reminder } };

        var fired = new List<ReminderDueEventArgs>();
        using var scheduler = new ReminderScheduler(() => store, () => { }, a => a());
        scheduler.ReminderDue += fired.Add;
        typeof(ReminderScheduler).GetMethod("CheckNow", Hidden)!.Invoke(scheduler, null);

        var due = Assert.Single(fired);
        Assert.Equal(previous, due.PreviousTriggeredAt);
        Assert.NotEqual(previous, reminder.LastTriggeredAt);

        var queue = new ReminderPopupQueue();
        Assert.True(queue.TryEnqueue(due.Reminder, due.SnoozeReopened, null, due.PreviousTriggeredAt));
        var context = PlaceholderContext.ForReminder(reminder);
        context.LastTriggeredAt = queue.Dequeue().PreviousTriggeredAt;
        Assert.Equal(PlaceholderEngine.FormatSpan(TimeSpan.FromHours(1), "short"),
            PlaceholderEngine.Resolve(reminder.Message, context));
    }
}

/// <summary>WinForms nesneleri STA iş parçacığı ister; hata çağırana aktarılır.</summary>
internal static class Sta
{
    public static void Run(Action action)
    {
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? error = null;
        var culture = System.Globalization.CultureInfo.CurrentUICulture;
        var thread = new Thread(() =>
        {
            System.Globalization.CultureInfo.CurrentUICulture = culture;
            try { action(); }
            catch (Exception ex) { error = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        error?.Throw();
    }
}
