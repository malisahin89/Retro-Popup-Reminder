using RetroPopup.Models;

namespace RetroPopup.Tests;

public class ReminderScheduleTests
{
    [Theory]
    [InlineData("09:00", 9, 0, 0)]
    [InlineData("13:30:15", 13, 30, 15)]
    [InlineData(" 0:5:9 ", 0, 5, 9)]
    [InlineData("23:59:59", 23, 59, 59)]
    public void TryParseTimeOfDay_AcceptsMinutesAndSeconds(string text, int h, int m, int s)
    {
        Assert.True(ReminderSchedule.TryParseTimeOfDay(text, out var time));
        Assert.Equal(new TimeSpan(h, m, s), time);
    }

    [Theory]
    [InlineData("")]
    [InlineData("24:00")]
    [InlineData("09:60")]
    [InlineData("09:00:60")]
    [InlineData("09")]
    [InlineData("aa:bb")]
    public void TryParseTimeOfDay_RejectsInvalid(string text)
    {
        Assert.False(ReminderSchedule.TryParseTimeOfDay(text, out _));
    }

    [Fact]
    public void FormatTime_UsesLegacyFormatWhenSecondsZero()
    {
        Assert.Equal("09:05", ReminderSchedule.FormatTime(new TimeSpan(9, 5, 0)));
        Assert.Equal("09:05:07", ReminderSchedule.FormatTime(new TimeSpan(9, 5, 7)));
    }

    [Fact]
    public void GetTimes_ParsesSortsAndDeduplicates()
    {
        var reminder = new Reminder { Times = new List<string> { "10:00:30", "bad", "09:00", "09:00:00", "10:00:30" } };
        var times = ReminderSchedule.GetTimes(reminder);
        Assert.Equal(new[] { new TimeSpan(9, 0, 0), new TimeSpan(10, 0, 30) }, times);
    }

    [Fact]
    public void OneTime_PreservesSeconds()
    {
        var at = new DateTime(2026, 12, 24, 10, 15, 42);
        var reminder = new Reminder { Kind = ScheduleKind.OneTime, OneTimeAt = at };
        Assert.Equal(at, ReminderSchedule.GetNextTrigger(reminder, at.AddMinutes(-1)));
        reminder.Completed = true;
        Assert.Null(ReminderSchedule.GetNextTrigger(reminder, at.AddMinutes(2)));
    }

    [Fact]
    public void Daily_ReturnsLatestMissedThenNextFutureWithSeconds()
    {
        var reminder = new Reminder
        {
            Kind = ScheduleKind.Daily,
            Times = new List<string> { "09:00", "13:30:15" },
            Days = new List<DayOfWeek>(),
        };
        var now = new DateTime(2026, 12, 24, 13, 31, 0);
        Assert.Equal(new DateTime(2026, 12, 24, 13, 30, 15), ReminderSchedule.GetNextTrigger(reminder, now));

        reminder.LastTriggeredAt = new DateTime(2026, 12, 24, 13, 30, 15);
        Assert.Equal(new DateTime(2026, 12, 25, 9, 0, 0), ReminderSchedule.GetNextTrigger(reminder, now));
    }

    [Fact]
    public void Daily_HandlesMidnightAndDaySelection()
    {
        var reminder = new Reminder
        {
            Kind = ScheduleKind.Daily,
            Times = new List<string> { "00:00:05" },
            Days = new List<DayOfWeek> { DayOfWeek.Friday },
        };
        var now = new DateTime(2026, 12, 24, 23, 59, 0); // Thursday
        reminder.LastTriggeredAt = now;
        Assert.Equal(new DateTime(2026, 12, 25, 0, 0, 5), ReminderSchedule.GetNextTrigger(reminder, now));
    }

    [Fact]
    public void Interval_LegacyMinutesConvertToSeconds()
    {
        var reminder = new Reminder
        {
            Kind = ScheduleKind.Interval,
            IntervalMinutes = 15,
            IntervalSeconds = 0,
            Anchor = new DateTime(2026, 12, 24, 10, 0, 0),
        };
        Assert.Equal(900, ReminderSchedule.GetIntervalSeconds(reminder));
        Assert.Equal(new DateTime(2026, 12, 24, 10, 15, 0),
            ReminderSchedule.GetNextTrigger(reminder, new DateTime(2026, 12, 24, 10, 5, 0)));
    }

    [Fact]
    public void Interval_SecondsPrecisionKeepsSecondsInAnchor()
    {
        Assert.Equal(new DateTime(2026, 12, 24, 10, 0, 37),
            ReminderSchedule.AlignAnchor(new DateTime(2026, 12, 24, 10, 0, 37, 450), 30));
        Assert.Equal(new DateTime(2026, 12, 24, 10, 0, 0),
            ReminderSchedule.AlignAnchor(new DateTime(2026, 12, 24, 10, 0, 37, 450), 60));

        var reminder = new Reminder
        {
            Kind = ScheduleKind.Interval,
            IntervalSeconds = 30,
            Anchor = new DateTime(2026, 12, 24, 10, 0, 37),
        };
        Assert.Equal(new DateTime(2026, 12, 24, 10, 1, 7),
            ReminderSchedule.GetNextTrigger(reminder, new DateTime(2026, 12, 24, 10, 0, 40)));
    }

    [Fact]
    public void Interval_ActiveHoursWindowHandlesOvernight()
    {
        var reminder = new Reminder
        {
            Kind = ScheduleKind.Interval,
            IntervalSeconds = 3600,
            Anchor = new DateTime(2026, 12, 24, 0, 0, 0),
            UseActiveHours = true,
            ActiveFrom = "22:00",
            ActiveTo = "06:00",
            LastTriggeredAt = new DateTime(2026, 12, 24, 10, 0, 0),
        };
        var next = ReminderSchedule.GetNextTrigger(reminder, new DateTime(2026, 12, 24, 10, 30, 0));
        Assert.Equal(new DateTime(2026, 12, 24, 22, 0, 0), next);
    }

    [Fact]
    public void PendingTriggers_AreFilteredAndSortedDeterministically()
    {
        var reminder = new Reminder { Kind = ScheduleKind.Chained };
        var a = new PendingTrigger { Id = Guid.Parse("00000000-0000-0000-0000-000000000002"), DueAt = new DateTime(2026, 1, 1, 10, 0, 0), CreatedAt = new DateTime(2026, 1, 1, 9, 0, 0) };
        var b = new PendingTrigger { Id = Guid.Parse("00000000-0000-0000-0000-000000000001"), DueAt = new DateTime(2026, 1, 1, 10, 0, 0), CreatedAt = new DateTime(2026, 1, 1, 9, 0, 0) };
        var future = new PendingTrigger { DueAt = new DateTime(2026, 1, 1, 12, 0, 0), CreatedAt = new DateTime(2026, 1, 1, 9, 0, 0) };
        reminder.PendingTriggers.AddRange(new[] { future, a, b });

        var due = ReminderSchedule.GetPendingTriggersDue(reminder, new DateTime(2026, 1, 1, 10, 5, 0));
        Assert.Equal(2, due.Count);
        Assert.Equal(b.Id, due[0].Id);
        Assert.Equal(new DateTime(2026, 1, 1, 10, 0, 0), ReminderSchedule.GetEarliestPendingDue(reminder));
    }


}
