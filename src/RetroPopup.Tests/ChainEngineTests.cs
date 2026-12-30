using RetroPopup.Models;
using RetroPopup.Services;

namespace RetroPopup.Tests;

public class ChainEngineTests
{
    private static ReminderStore StoreWith(params Reminder[] reminders)
    {
        var store = new ReminderStore { Reminders = reminders.ToList() };
        ReminderStoreManager.Normalize(store);
        return store;
    }

    private static Reminder Source(string title = "source") =>
        new() { Title = title, Kind = ScheduleKind.Daily, Times = new List<string> { "09:00" } };

    private static Reminder Dependent(params Guid[] sources) =>
        new()
        {
            Title = "dependent",
            Kind = ScheduleKind.Chained,
            Sources = sources.ToList(),
            DelaySeconds = 30,
        };

    [Fact]
    public void Any_CreatesPendingPerSourceEvent()
    {
        var source = Source();
        var dep = Dependent(source.Id);
        var store = StoreWith(source, dep);
        var at = new DateTime(2026, 1, 1, 10, 0, 0);

        Assert.True(ChainEngine.ApplySourceEvent(store, source.Id, ChainEventKind.Opened, at));
        Assert.Single(dep.PendingTriggers);
        Assert.Equal(at.AddSeconds(30), dep.PendingTriggers[0].DueAt);

        Assert.True(ChainEngine.ApplySourceEvent(store, source.Id, ChainEventKind.Opened, at.AddSeconds(10)));
        Assert.Equal(2, dep.PendingTriggers.Count);
        Assert.Equal(at.AddSeconds(40), dep.PendingTriggers[1].DueAt);
    }

    [Fact]
    public void All_WaitsForEverySource_ThenStartsFromLatest()
    {
        var s1 = Source("a");
        var s2 = Source("b");
        var dep = Dependent(s1.Id, s2.Id);
        dep.SourceRule = ChainSourceRule.All;
        var store = StoreWith(s1, s2, dep);
        var at = new DateTime(2026, 1, 1, 10, 0, 0);

        Assert.True(ChainEngine.ApplySourceEvent(store, s1.Id, ChainEventKind.Opened, at));
        Assert.Empty(dep.PendingTriggers);
        Assert.Contains(s1.Id, dep.SatisfiedSources.Keys);

        Assert.True(ChainEngine.ApplySourceEvent(store, s2.Id, ChainEventKind.Opened, at.AddSeconds(25)));
        Assert.Single(dep.PendingTriggers);
        Assert.Equal(at.AddSeconds(55), dep.PendingTriggers[0].DueAt);
        Assert.Empty(dep.SatisfiedSources);

        // Yeni tur bağımsız başlar.
        Assert.True(ChainEngine.ApplySourceEvent(store, s2.Id, ChainEventKind.Opened, at.AddSeconds(100)));
        Assert.Single(dep.PendingTriggers);
        Assert.Contains(s2.Id, dep.SatisfiedSources.Keys);
    }

    [Fact]
    public void All_UpdatesExistingSourceTimeBeforeRoundCompletes()
    {
        var s1 = Source("a");
        var s2 = Source("b");
        var dep = Dependent(s1.Id, s2.Id);
        dep.SourceRule = ChainSourceRule.All;
        dep.DelaySeconds = 10;
        var store = StoreWith(s1, s2, dep);
        var at = new DateTime(2026, 1, 1, 10, 0, 0);

        ChainEngine.ApplySourceEvent(store, s1.Id, ChainEventKind.Opened, at);
        ChainEngine.ApplySourceEvent(store, s1.Id, ChainEventKind.Opened, at.AddSeconds(50));
        ChainEngine.ApplySourceEvent(store, s2.Id, ChainEventKind.Opened, at.AddSeconds(60));
        Assert.Single(dep.PendingTriggers);
        Assert.Equal(at.AddSeconds(70), dep.PendingTriggers[0].DueAt);
    }

    [Fact]
    public void CountFrom_Closed_RespectsAutoDismissSetting()
    {
        var source = Source();
        var dep = Dependent(source.Id);
        dep.CountFrom = ChainCountFrom.Closed;
        dep.CountAutoDismiss = false;
        var store = StoreWith(source, dep);
        var at = new DateTime(2026, 1, 1, 10, 0, 0);

        Assert.False(ChainEngine.ApplySourceEvent(store, source.Id, ChainEventKind.AutoDismissed, at));
        Assert.False(ChainEngine.ApplySourceEvent(store, source.Id, ChainEventKind.Snoozed, at));
        Assert.True(ChainEngine.ApplySourceEvent(store, source.Id, ChainEventKind.Closed, at.AddSeconds(5)));
        Assert.Single(dep.PendingTriggers);

        dep.CountAutoDismiss = true;
        dep.PendingTriggers.Clear();
        Assert.True(ChainEngine.ApplySourceEvent(store, source.Id, ChainEventKind.AutoDismissed, at.AddSeconds(10)));
        Assert.Single(dep.PendingTriggers);
    }

    [Theory]
    [InlineData(ChainCountFrom.Opened, ChainEventKind.Opened, true)]
    [InlineData(ChainCountFrom.Opened, ChainEventKind.Closed, false)]
    [InlineData(ChainCountFrom.ActionInvoked, ChainEventKind.ActionInvoked, true)]
    [InlineData(ChainCountFrom.ActionInvoked, ChainEventKind.Closed, false)]
    [InlineData(ChainCountFrom.SnoozeReopened, ChainEventKind.SnoozeReopened, true)]
    [InlineData(ChainCountFrom.SnoozeReopened, ChainEventKind.Opened, false)]
    public void CountFrom_MatchesExpectedEvent(ChainCountFrom countFrom, ChainEventKind evt, bool expected)
    {
        var source = Source();
        var dep = Dependent(source.Id);
        dep.CountFrom = countFrom;
        var store = StoreWith(source, dep);
        Assert.Equal(expected, ChainEngine.ApplySourceEvent(store, source.Id, evt, DateTime.Now));
    }

    [Fact]
    public void DisabledSourceOrDependent_ProducesNoEvent()
    {
        var source = Source();
        var dep = Dependent(source.Id);
        var store = StoreWith(source, dep);

        source.Enabled = false;
        Assert.False(ChainEngine.ApplySourceEvent(store, source.Id, ChainEventKind.Opened, DateTime.Now));
        source.Enabled = true;
        dep.Enabled = false;
        Assert.False(ChainEngine.ApplySourceEvent(store, source.Id, ChainEventKind.Opened, DateTime.Now));
        Assert.Empty(dep.PendingTriggers);
    }

    [Fact]
    public void WouldCreateCycle_DetectsSelfAndIndirectLoops()
    {
        var a = Source("a");
        var b = Source("b");
        var c = Source("c");
        var list = new List<Reminder> { a, b, c };
        b.Sources.Add(a.Id);
        c.Sources.Add(b.Id);

        Assert.True(ChainEngine.WouldCreateCycle(list, a.Id, new[] { a.Id }));
        Assert.True(ChainEngine.WouldCreateCycle(list, a.Id, new[] { c.Id }));
        Assert.True(ChainEngine.WouldCreateCycle(list, a.Id, new[] { b.Id }));
        Assert.False(ChainEngine.WouldCreateCycle(list, c.Id, new[] { a.Id, b.Id }));
    }

    [Fact]
    public void Normalize_CleansMissingAndSelfReferences_DisablesOrphan()
    {
        var a = Source("a");
        var orphan = Dependent(Guid.NewGuid());
        orphan.Sources.Add(orphan.Id);
        var store = StoreWith(a, orphan);

        Assert.Empty(orphan.Sources);
        Assert.False(orphan.Enabled);
    }

    [Fact]
    public void Normalize_BreaksExistingCycleAndDisablesOwner()
    {
        var a = Source("a");
        var b = Source("b");
        a.Sources.Add(b.Id);
        b.Sources.Add(a.Id);
        var store = StoreWith(a, b);

        Assert.True(!a.Enabled || !b.Enabled);
        Assert.False(a.Sources.Contains(b.Id) && b.Sources.Contains(a.Id));
    }

    [Fact]
    public void Normalize_KeepsValidChainReferencesAndPendingTriggers()
    {
        var source = Source();
        var dep = Dependent(source.Id);
        dep.PendingTriggers.Add(new PendingTrigger
        {
            Id = Guid.NewGuid(),
            DueAt = new DateTime(2026, 1, 2, 10, 0, 0),
            SourceId = source.Id,
            Reason = ChainEventKind.Opened,
            CreatedAt = new DateTime(2026, 1, 1, 10, 0, 0),
        });
        var store = StoreWith(source, dep);

        Assert.True(dep.Enabled);
        Assert.Equal(new[] { source.Id }, dep.Sources);
        Assert.Single(dep.PendingTriggers);
    }
}
