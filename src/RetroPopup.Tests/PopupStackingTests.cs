using System.Reflection;
using RetroPopup.Models;
using RetroPopup.Services;
using Xunit;

namespace RetroPopup.Tests;

public class PopupStackingTests
{
    [Fact]
    public void Scheduler_FiresChainedReminderOnceWhenManyTriggersAreDue()
    {
        var now = DateTime.Now;
        var dependent = new Reminder { Title = "B", Kind = ScheduleKind.Chained };
        for (int i = 1; i <= 30; i++)
            dependent.PendingTriggers.Add(new PendingTrigger { DueAt = now.AddMinutes(-i), CreatedAt = now.AddHours(-1) });
        var future = new PendingTrigger { DueAt = now.AddHours(1), CreatedAt = now };
        dependent.PendingTriggers.Add(future);
        var store = new ReminderStore { Reminders = new List<Reminder> { dependent } };

        var fired = new List<ReminderDueEventArgs>();
        using var scheduler = new ReminderScheduler(() => store, () => { }, a => a());
        scheduler.ReminderDue += fired.Add;
        typeof(ReminderScheduler).GetMethod("CheckNow", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(scheduler, null);

        var only = Assert.Single(fired);
        Assert.Equal(now.AddMinutes(-1), only.PendingTrigger!.DueAt);
        Assert.Equal(1, dependent.TriggerCount);
        Assert.Same(future, Assert.Single(dependent.PendingTriggers));
    }

    [Fact]
    public void Queue_SkipsReminderAlreadyWaitingOrOnScreen()
    {
        var a = new Reminder { Title = "A" };
        var b = new Reminder { Title = "B" };
        var queue = new ReminderPopupQueue();

        Assert.False(queue.TryEnqueue(a, false, a.Id));
        Assert.True(queue.TryEnqueue(b, false, a.Id));
        Assert.False(queue.TryEnqueue(b, false, a.Id));
        Assert.Equal(1, queue.Count);
        Assert.Same(b, queue.Dequeue().Reminder);
        Assert.True(queue.TryEnqueue(a, false, null));
    }

    [Fact]
    public void Queue_KeepsSnoozeReopenWhileOldPopupIsClosing()
    {
        var a = new Reminder { Title = "A" };
        var queue = new ReminderPopupQueue();
        Assert.True(queue.TryEnqueue(a, true, a.Id));
        Assert.True(queue.Dequeue().SnoozeReopened);
    }
}
