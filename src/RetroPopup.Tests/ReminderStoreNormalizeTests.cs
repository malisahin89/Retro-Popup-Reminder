using RetroPopup.Models;
using RetroPopup.Services;

namespace RetroPopup.Tests;

public class ReminderStoreNormalizeTests
{
    [Fact]
    public void LegacyJson_LoadsWithDefaultsAndIntervalConversion()
    {
        var id = Guid.NewGuid();
        string json = $$"""
        {
          "snoozeMinutes": 10,
          "snoozeMinutesSecondary": 120,
          "reminders": [
            {
              "id": "{{id}}",
              "title": "Legacy",
              "kind": "interval",
              "intervalMinutes": 15,
              "enabled": true
            }
          ]
        }
        """;

        var store = ReminderStoreManager.Deserialize(json);
        var reminder = Assert.Single(store.Reminders);
        Assert.Equal(15 * 60, reminder.IntervalSeconds);
        Assert.Equal(15, reminder.IntervalMinutes);
        Assert.Equal(10, store.SnoozeMinutes);
        Assert.NotNull(reminder.Anchor);
        Assert.Equal(ChainSourceRule.Any, reminder.SourceRule);
        Assert.Equal(ChainCountFrom.Opened, reminder.CountFrom);
        Assert.True(reminder.CountAutoDismiss);
    }

    [Fact]
    public void Serialization_WritesIntervalMinutesOnlyWhenWholeMinutes()
    {
        var store = new ReminderStore
        {
            Reminders = new List<Reminder>
            {
                new() { Kind = ScheduleKind.Interval, IntervalSeconds = 90 },
                new() { Kind = ScheduleKind.Interval, IntervalSeconds = 120 },
            },
        };
        ReminderStoreManager.Normalize(store);
        string json = ReminderStoreManager.Serialize(store);

        Assert.Equal(90, store.Reminders[0].IntervalSeconds);
        Assert.Equal(0, store.Reminders[0].IntervalMinutes);
        Assert.Equal(120, store.Reminders[1].IntervalSeconds);
        Assert.Equal(2, store.Reminders[1].IntervalMinutes);

        var reloaded = ReminderStoreManager.Deserialize(json);
        Assert.Equal(90, reloaded.Reminders[0].IntervalSeconds);
        Assert.Equal(120, reloaded.Reminders[1].IntervalSeconds);
    }

    [Fact]
    public void Serialization_OmitsZeroIntervalMinutesForNonWholeMinutes()
    {
        var store = new ReminderStore
        {
            Reminders = new List<Reminder>
            {
                new() { Kind = ScheduleKind.Interval, IntervalSeconds = 45 },
            },
        };
        ReminderStoreManager.Normalize(store);
        string json = ReminderStoreManager.Serialize(store);
        Assert.DoesNotContain("\"intervalMinutes\"", json);
        Assert.Contains("\"intervalSeconds\": 45", json);
    }

    [Fact]
    public void Serialization_KeepsPendingTriggersAndSatisfiedSources()
    {
        var sourceId = Guid.NewGuid();
        var depId = Guid.NewGuid();
        var pendingId = Guid.NewGuid();
        var store = new ReminderStore
        {
            Reminders = new List<Reminder>
            {
                new() { Id = sourceId, Title = "src", Kind = ScheduleKind.Daily },
                new()
                {
                    Id = depId,
                    Kind = ScheduleKind.Chained,
                    Sources = new List<Guid> { sourceId },
                    SourceRule = ChainSourceRule.All,
                    DelaySeconds = 30,
                    SatisfiedSources = new Dictionary<Guid, DateTime> { [sourceId] = new DateTime(2026, 1, 1, 10, 0, 0) },
                    PendingTriggers = new List<PendingTrigger>
                    {
                        new() { Id = pendingId, DueAt = new DateTime(2026, 1, 1, 10, 0, 30), SourceId = sourceId, Reason = ChainEventKind.Opened, CreatedAt = new DateTime(2026, 1, 1, 10, 0, 0) },
                    },
                },
            },
        };

        var reloaded = ReminderStoreManager.Deserialize(ReminderStoreManager.Serialize(store));
        var dep = reloaded.Reminders.Single(r => r.Id == depId);
        Assert.Equal(ChainSourceRule.All, dep.SourceRule);
        Assert.Equal(30, dep.DelaySeconds);
        Assert.Equal(pendingId, Assert.Single(dep.PendingTriggers).Id);
        Assert.Equal(new DateTime(2026, 1, 1, 10, 0, 0), dep.SatisfiedSources[sourceId]);
    }

    [Fact]
    public void Normalize_TimesParsesSecondsAndClamps()
    {
        var store = new ReminderStore
        {
            Reminders = new List<Reminder>
            {
                new() { Kind = ScheduleKind.Daily, Times = new List<string> { "13:30:15", "09:00:00", "bad", "13:30:15" } },
            },
        };
        ReminderStoreManager.Normalize(store);
        Assert.Equal(new[] { "09:00", "13:30:15" }, store.Reminders[0].Times);
        Assert.Equal(ReminderSchedule.MaxIntervalSeconds, ReminderSchedule.GetIntervalSeconds(new Reminder { IntervalSeconds = int.MaxValue }));
    }

    [Fact]
    public void Normalize_ClampsDelayAndInterval()
    {
        var store = new ReminderStore
        {
            Reminders = new List<Reminder>
            {
                new()
                {
                    Kind = ScheduleKind.Chained,
                    Sources = new List<Guid>(),
                    DelaySeconds = int.MaxValue,
                    IntervalSeconds = -5,
                    IntervalMinutes = 0,
                },
            },
        };
        ReminderStoreManager.Normalize(store);
        Assert.Equal(ReminderSchedule.MaxDelaySeconds, store.Reminders[0].DelaySeconds);
        Assert.Equal(3600, store.Reminders[0].IntervalSeconds);
        Assert.False(store.Reminders[0].Enabled);
    }

}
