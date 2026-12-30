using RetroPopup.Models;
using RetroPopup.Services;

namespace RetroPopup.Tests;

public class RuntimeStateTests
{
    private static readonly DateTime Now = DateTime.Now;

    [Fact]
    public void CopyMatching_TransfersStateByIdWithDeepCopiedLists()
    {
        Guid sourceId = Guid.NewGuid();
        var live = new Reminder { Kind = ScheduleKind.Chained, Sources = { sourceId } };
        var edit = new ReminderStore { Reminders = { new Reminder { Id = live.Id, Kind = ScheduleKind.Chained, Sources = { sourceId }, Title = "edited" } } };
        live.LastTriggeredAt = Now;
        live.Completed = true;
        live.SnoozeUntil = Now.AddMinutes(5);
        live.SnoozeCount = 2;
        live.TriggerCount = 7;
        live.PendingTriggers.Add(new PendingTrigger { DueAt = Now.AddMinutes(1), SourceId = sourceId });
        live.SatisfiedSources[sourceId] = Now;

        ReminderRuntimeState.CopyMatching(new ReminderStore { Reminders = { live, new Reminder() } }, edit);

        var copy = Assert.Single(edit.Reminders);
        Assert.Equal("edited", copy.Title);
        Assert.Equal(Now, copy.LastTriggeredAt);
        Assert.True(copy.Completed);
        Assert.Equal(live.SnoozeUntil, copy.SnoozeUntil);
        Assert.Equal(2, copy.SnoozeCount);
        Assert.Equal(7, copy.TriggerCount);
        Assert.Equal(live.PendingTriggers[0].Id, Assert.Single(copy.PendingTriggers).Id);
        Assert.NotSame(live.PendingTriggers[0], copy.PendingTriggers[0]);
        live.PendingTriggers.Clear();
        live.SatisfiedSources.Clear();
        Assert.Single(copy.PendingTriggers);
        Assert.Single(copy.SatisfiedSources);
    }

    [Fact]
    public void CopyMatching_SkipsRemindersRescheduledInEditor()
    {
        var live = new Reminder { OneTimeAt = Now.AddDays(-1), Completed = true };
        var edited = new Reminder { Id = live.Id, OneTimeAt = Now.AddDays(1) };
        ReminderRuntimeState.CopyMatching(new ReminderStore { Reminders = { live } }, new ReminderStore { Reminders = { edited } });
        Assert.False(edited.Completed);
    }

    [Fact]
    public void ResetForReenable_DropsOnlyOverdueTriggers()
    {
        var reminder = new Reminder
        {
            Kind = ScheduleKind.Chained,
            SnoozeUntil = Now.AddMinutes(-1),
            PendingTriggers =
            {
                new PendingTrigger { DueAt = Now.AddMinutes(-1) },
                new PendingTrigger { DueAt = Now.AddMinutes(1) },
            },
        };
        ReminderRuntimeState.ResetForReenable(reminder, Now);
        Assert.Null(reminder.SnoozeUntil);
        Assert.Equal(Now.AddMinutes(1), Assert.Single(reminder.PendingTriggers).DueAt);
        Assert.Equal(Now, reminder.LastTriggeredAt);
    }

    [Fact]
    public void TransitiveDependents_FollowChainRegardlessOfListOrderAndSurviveCycles()
    {
        var a = new Reminder { Title = "A" };
        var b = new Reminder { Title = "B", Sources = { a.Id } };
        var c = new Reminder { Title = "C", Sources = { b.Id } };
        var other = new Reminder { Title = "X" };

        foreach (var order in new[] { new[] { a, b, c, other }, new[] { c, other, b, a } })
            Assert.Equal(new[] { "B", "C" }, ChainEngine.GetTransitiveDependents(order, a.Id).Select(r => r.Title));

        a.Sources.Add(c.Id);
        Assert.Equal(new[] { "B", "C" }, ChainEngine.GetTransitiveDependents(new[] { a, b, c }, a.Id).Select(r => r.Title));
    }

    // ===== İçe aktarma =====

    private static Reminder Import(ReminderStore target, Reminder incoming, ImportCollisionPolicy policy)
    {
        var source = new ReminderStore { Reminders = { incoming } };
        ReminderStoreManager.Normalize(source);
        var export = TransferService.BuildExport(source, new PopupConfig(), new ExportRequest());
        var result = TransferService.ApplyImport(target, new PopupConfig(), export.Envelope,
            new ImportOptions { CollisionPolicy = policy });
        Assert.True(result.Success);
        return target.Reminders.Single(r => r.Id == result.Summary.ReminderIdMap[incoming.Id]);
    }

    [Theory]
    [InlineData(ImportCollisionPolicy.Merge, -1)]
    [InlineData(ImportCollisionPolicy.Merge, 1)]
    [InlineData(ImportCollisionPolicy.NewCopy, -1)]
    [InlineData(ImportCollisionPolicy.NewCopy, 1)]
    [InlineData(ImportCollisionPolicy.Replace, -1)]
    [InlineData(ImportCollisionPolicy.Replace, 1)]
    public void Import_OneTimeRunsOnlyWhenItsDateIsInTheFuture(ImportCollisionPolicy policy, int days)
    {
        Guid id = Guid.NewGuid();
        var target = new ReminderStore { Reminders = { new Reminder { Id = id, OneTimeAt = Now.AddDays(-9), Completed = true } } };
        var imported = Import(target, new Reminder { Id = id, OneTimeAt = Now.AddDays(days) }, policy);

        Assert.Equal(days < 0, imported.Completed);
        Assert.Equal(days > 0, ReminderSchedule.GetNextTrigger(imported, DateTime.Now).HasValue);
    }

    [Theory]
    [InlineData(ImportCollisionPolicy.Merge, ScheduleKind.Daily)]
    [InlineData(ImportCollisionPolicy.NewCopy, ScheduleKind.Daily)]
    [InlineData(ImportCollisionPolicy.Replace, ScheduleKind.Daily)]
    [InlineData(ImportCollisionPolicy.Merge, ScheduleKind.Interval)]
    [InlineData(ImportCollisionPolicy.NewCopy, ScheduleKind.Interval)]
    [InlineData(ImportCollisionPolicy.Replace, ScheduleKind.Interval)]
    public void Import_OldRecurringDoesNotFireImmediately(ImportCollisionPolicy policy, ScheduleKind kind)
    {
        Guid id = Guid.NewGuid();
        var target = new ReminderStore { Reminders = { new Reminder { Id = id, OneTimeAt = Now.AddDays(-9), Completed = true } } };
        var imported = Import(target, new Reminder
        {
            Id = id, Kind = kind, IntervalSeconds = 3600,
            Anchor = Now.AddDays(-30), LastTriggeredAt = Now.AddDays(-30), SnoozeUntil = Now.AddDays(-29),
        }, policy);

        var at = DateTime.Now;
        Assert.True(ReminderSchedule.GetNextTrigger(imported, at) > at);
    }

    [Fact]
    public void ImportMerge_KeepsStateWhenScheduleIsUnchanged()
    {
        Guid id = Guid.NewGuid();
        var target = new ReminderStore { Reminders = { new Reminder { Id = id, OneTimeAt = Now.AddDays(-1), Completed = true, SnoozeUntil = Now.AddHours(1) } } };
        var imported = Import(target, new Reminder { Id = id, Title = "new", OneTimeAt = Now.AddDays(-1) }, ImportCollisionPolicy.Merge);
        Assert.Equal("new", imported.Title);
        Assert.True(imported.Completed);
        Assert.Equal(Now.AddHours(1), imported.SnoozeUntil);
    }
}
