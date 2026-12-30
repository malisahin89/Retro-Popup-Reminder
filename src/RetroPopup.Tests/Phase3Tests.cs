using System.Drawing;
using System.Globalization;
using System.Reflection;
using RetroPopup.Models;
using RetroPopup.Properties;
using RetroPopup.Rendering;
using RetroPopup.Services;

namespace RetroPopup.Tests;

public class PlaceholderEngineTests
{
    private static PlaceholderContext SampleContext() => new()
    {
        Now = new DateTime(2026, 12, 25, 14, 5, 9),
        TargetTime = new DateTime(2026, 12, 25, 15, 7, 12),
        LastTriggeredAt = new DateTime(2026, 12, 25, 13, 0, 0),
        TriggerCount = 4,
        SnoozeCount = 2,
        Title = "Reminder title",
        Name = "Ayse",
        Tags = new[] { "work", "urgent" },
        Culture = CultureInfo.InvariantCulture,
    };

    [Fact]
    public void Resolve_FormatsDateAndTimeKeys()
    {
        var ctx = SampleContext();
        Assert.Equal("2026-12-25", PlaceholderEngine.Resolve("{date:iso}", ctx));
        Assert.Equal("14:05:09", PlaceholderEngine.Resolve("{time:seconds}", ctx));
        Assert.Equal("2026-12-25 14:05:09", PlaceholderEngine.Resolve("{datetime:iso}", ctx));
        Assert.Equal("14-05", PlaceholderEngine.Resolve("{time:HH-mm}", ctx));
        Assert.Equal("2026/12/25", PlaceholderEngine.Resolve("{date:yyyy/MM/dd}", ctx));
        Assert.Equal("20261225", PlaceholderEngine.Resolve("{datetime:yyyyMMdd}", ctx));
        Assert.Equal(ctx.Now.ToString("d", CultureInfo.InvariantCulture), PlaceholderEngine.Resolve("{date:short}", ctx));
        Assert.Equal("2026-12-25", PlaceholderEngine.Resolve("{DATE:iso}", ctx));
    }

    [Fact]
    public void Resolve_FormatsCountdownAndElapsed()
    {
        var ctx = SampleContext();
        Assert.Equal("3723", PlaceholderEngine.Resolve("{countdown:seconds}", ctx));
        Assert.Equal("01:02:03", PlaceholderEngine.Resolve("{countdown:clock}", ctx));
        Assert.Equal("3909", PlaceholderEngine.Resolve("{elapsed:seconds}", ctx));
        Assert.Equal("01:05:09", PlaceholderEngine.Resolve("{elapsed:clock}", ctx));
        Assert.Equal("0", PlaceholderEngine.Resolve("{countdown:seconds}", new PlaceholderContext
        {
            Now = new DateTime(2026, 1, 1, 12, 0, 0),
            TargetTime = new DateTime(2026, 1, 1, 11, 0, 0),
        }));
        Assert.Equal("0", PlaceholderEngine.Resolve("{elapsed:seconds}", new PlaceholderContext
        {
            Now = new DateTime(2026, 1, 1, 12, 0, 0),
            LastTriggeredAt = new DateTime(2026, 1, 1, 13, 0, 0),
        }));
    }

    [Fact]
    public void Resolve_ExpandsReminderInfoCountersAndTags()
    {
        var ctx = SampleContext();
        Assert.Equal("4", PlaceholderEngine.Resolve("{triggerCount}", ctx));
        Assert.Equal("4", PlaceholderEngine.Resolve("{trigger_count}", ctx));
        Assert.Equal("4", PlaceholderEngine.Resolve("{triggers}", ctx));
        Assert.Equal("2", PlaceholderEngine.Resolve("{snoozeCount}", ctx));
        Assert.Equal("2", PlaceholderEngine.Resolve("{snooze_count}", ctx));
        Assert.Equal("2", PlaceholderEngine.Resolve("{snoozes}", ctx));
        Assert.Equal("Reminder title", PlaceholderEngine.Resolve("{title}", ctx));
        Assert.Equal("Ayse", PlaceholderEngine.Resolve("{name}", ctx));
        Assert.Equal("work, urgent", PlaceholderEngine.Resolve("{tags}", ctx));
        Assert.Equal("work|urgent", PlaceholderEngine.Resolve("{tags:|}", ctx));
    }

    [Fact]
    public void Resolve_EscapesBracesPreservesUnknownAndPartialTokens()
    {
        var ctx = SampleContext();
        Assert.Equal("{date}", PlaceholderEngine.Resolve("{{date}}", ctx));
        Assert.Equal("{}", PlaceholderEngine.Resolve("{{}}", ctx));
        Assert.Equal("A {unknown} B", PlaceholderEngine.Resolve("A {unknown} B", ctx));
        Assert.Equal("{foo:bar}", PlaceholderEngine.Resolve("{foo:bar}", ctx));
        Assert.Equal("x {broken", PlaceholderEngine.Resolve("x {broken", ctx));
        Assert.Equal("literal } brace", PlaceholderEngine.Resolve("literal } brace", ctx));
        Assert.Equal("plain text", PlaceholderEngine.Resolve("plain text", ctx));
        Assert.Equal(string.Empty, PlaceholderEngine.Resolve(null, ctx));
        Assert.Equal(string.Empty, PlaceholderEngine.Resolve(string.Empty, ctx));
        Assert.Equal("{random}", PlaceholderEngine.Resolve("{random}", ctx));
    }

    [Fact]
    public void Resolve_RandomUsesSampleFirstAndSeedableRandomOtherwise()
    {
        var sample = new PlaceholderContext { Sample = true };
        Assert.Equal("A", PlaceholderEngine.Resolve("{random:A|B|C}", sample));
        Assert.Equal("Only", PlaceholderEngine.Resolve("{random:Only}", sample));

        var seeded = new PlaceholderContext { Random = new Random(42) };
        string first = PlaceholderEngine.Resolve("{random:A|B|C}", seeded);
        Assert.Contains(first, new[] { "A", "B", "C" });

        var seededAgain = new PlaceholderContext { Random = new Random(42) };
        Assert.Equal(first, PlaceholderEngine.Resolve("{random:A|B|C}", seededAgain));
    }

    [Fact]
    public void FindUnknownKeys_ReportsUniqueUnknownKeysAndIgnoresEscapes()
    {
        var keys = PlaceholderEngine.FindUnknownKeys(
            "{{escaped}} {title} {foo} {FOO} {bar:baz} {random:A|B} {triggerCount}");
        Assert.Equal(new[] { "foo", "bar" }, keys);
        Assert.True(PlaceholderEngine.HasUnknownKeys("{nope}"));
        Assert.False(PlaceholderEngine.HasUnknownKeys("{{nope}} {title}"));
        Assert.Empty(PlaceholderEngine.FindUnknownKeys(null));
    }

    [Fact]
    public void ContextForReminder_UsesSnoozeOrNextTriggerAndTags()
    {
        var tag1 = new Tag { Id = Guid.NewGuid(), Name = "Work" };
        var tag2 = new Tag { Id = Guid.NewGuid(), Name = "Home" };
        var now = new DateTime(2026, 12, 25, 10, 0, 0);
        var reminder = new Reminder
        {
            Kind = ScheduleKind.OneTime,
            OneTimeAt = new DateTime(2026, 12, 31, 9, 30, 0),
            LastTriggeredAt = new DateTime(2026, 12, 24, 9, 0, 0),
            TriggerCount = 5,
            SnoozeCount = 3,
            Title = "Title",
            Name = "Name",
            TagIds = new List<Guid> { tag2.Id, Guid.NewGuid(), tag1.Id },
        };

        var ctx = PlaceholderContext.ForReminder(reminder, new[] { tag1, tag2 }, now, sample: true);
        Assert.Equal(now, ctx.Now);
        Assert.Equal(reminder.OneTimeAt, ctx.TargetTime);
        Assert.Equal(reminder.LastTriggeredAt, ctx.LastTriggeredAt);
        Assert.Equal(5, ctx.TriggerCount);
        Assert.Equal(3, ctx.SnoozeCount);
        Assert.Equal("Title", ctx.Title);
        Assert.Equal("Name", ctx.Name);
        Assert.Equal(new[] { "Home", "Work" }, ctx.Tags);
        Assert.True(ctx.Sample);
        Assert.Null(ctx.Random);

        reminder.SnoozeUntil = new DateTime(2026, 12, 25, 10, 5, 0);
        var snoozed = PlaceholderContext.ForReminder(reminder, new[] { tag1, tag2 }, now, sample: false);
        Assert.Equal(reminder.SnoozeUntil, snoozed.TargetTime);
        Assert.NotNull(snoozed.Random);
    }

    [Fact]
    public void ContextForReminder_RecurringTargetIsNextTrigger()
    {
        var now = new DateTime(2026, 12, 25, 10, 0, 0);
        var reminder = new Reminder
        {
            Kind = ScheduleKind.Daily,
            Times = new List<string> { "09:00", "18:00" },
            Days = new List<DayOfWeek>(),
        };
        var expected = ReminderSchedule.GetNextTrigger(reminder, now);
        var ctx = PlaceholderContext.ForReminder(reminder, null, now);
        Assert.NotNull(expected);
        Assert.Equal(expected, ctx.TargetTime);
    }
}

public class SnoozeServiceTests
{
    [Fact]
    public void Resolve_UsesGlobalSettingsWhenReminderUsesGlobalOrNull()
    {
        var store = new ReminderStore { SnoozeMinutes = 5, SnoozeMinutesSecondary = 60 };
        var plan = SnoozeService.Resolve(store, new Reminder());
        Assert.True(plan.UseGlobal);
        Assert.Equal(0, plan.MaxCount);
        Assert.False(plan.MaxReached);
        Assert.Equal(2, plan.Buttons.Count);
        Assert.Equal(300, plan.Buttons[0].Seconds);
        Assert.Equal(3600, plan.Buttons[1].Seconds);
        Assert.Equal(SnoozeService.FormatLabel(300), plan.Buttons[0].Label);

        store.SnoozeMinutesSecondary = 0;
        plan = SnoozeService.Resolve(store, new Reminder());
        Assert.Single(plan.Buttons);

        store.SnoozeMinutesSecondary = 5;
        plan = SnoozeService.Resolve(store, new Reminder());
        Assert.Single(plan.Buttons);

        var custom = new Reminder
        {
            Snooze = new SnoozeSettings { UseGlobal = true, ButtonCount = 0 },
        };
        plan = SnoozeService.Resolve(store, custom);
        Assert.Single(plan.Buttons);

        plan = SnoozeService.Resolve(null, null);
        // Varsayılan store: 5 dk + 60 dk
        Assert.Equal(2, plan.Buttons.Count);
        Assert.Equal(300, plan.Buttons[0].Seconds);
        Assert.Equal(3600, plan.Buttons[1].Seconds);
    }

    [Fact]
    public void Resolve_CustomSupportsZeroOneTwoButtonsAndZeroDuration()
    {
        var reminder = new Reminder
        {
            Snooze = new SnoozeSettings
            {
                UseGlobal = false,
                ButtonCount = 0,
                DurationSeconds = 300,
                Duration2Seconds = 3600,
            },
        };
        Assert.Empty(SnoozeService.Resolve(new ReminderStore(), reminder).Buttons);

        reminder.Snooze.ButtonCount = 1;
        var one = SnoozeService.Resolve(new ReminderStore(), reminder);
        Assert.False(one.UseGlobal);
        Assert.Equal(300, Assert.Single(one.Buttons).Seconds);

        reminder.Snooze.ButtonCount = 2;
        reminder.Snooze.Label = "  Later  ";
        reminder.Snooze.Label2 = "Much later";
        var two = SnoozeService.Resolve(new ReminderStore(), reminder);
        Assert.Equal(2, two.Buttons.Count);
        Assert.Equal("Later", two.Buttons[0].Label);
        Assert.Equal("Much later", two.Buttons[1].Label);

        reminder.Snooze.DurationSeconds = 45;
        reminder.Snooze.Label = "";
        two = SnoozeService.Resolve(new ReminderStore(), reminder);
        Assert.Equal(45, two.Buttons[0].Seconds);
        Assert.Equal(Strings.Get("SnoozeSecond", 45), two.Buttons[0].Label);

        reminder.Snooze.DurationSeconds = 0;
        Assert.Empty(SnoozeService.Resolve(new ReminderStore(), reminder).Buttons);

        reminder.Snooze.DurationSeconds = 300;
        reminder.Snooze.Duration2Seconds = 0;
        var single = SnoozeService.Resolve(new ReminderStore(), reminder);
        Assert.Single(single.Buttons);
        Assert.Equal(300, single.Buttons[0].Seconds);
    }

    [Fact]
    public void Resolve_EnforcesMaximumSnoozeCountAndUnlimitedZero()
    {
        var reminder = new Reminder
        {
            SnoozeCount = 1,
            Snooze = new SnoozeSettings
            {
                UseGlobal = false,
                ButtonCount = 2,
                DurationSeconds = 10,
                Duration2Seconds = 20,
                MaxCount = 2,
            },
        };
        var allowed = SnoozeService.Resolve(new ReminderStore(), reminder);
        Assert.Equal(2, allowed.Buttons.Count);
        Assert.Equal(2, allowed.MaxCount);
        Assert.False(allowed.MaxReached);

        reminder.SnoozeCount = 2;
        var blocked = SnoozeService.Resolve(new ReminderStore(), reminder);
        Assert.Empty(blocked.Buttons);
        Assert.True(blocked.MaxReached);
        Assert.Equal(2, blocked.MaxCount);

        reminder.SnoozeCount = 99;
        reminder.Snooze.MaxCount = 0;
        var unlimited = SnoozeService.Resolve(new ReminderStore(), reminder);
        Assert.Equal(2, unlimited.Buttons.Count);
        Assert.False(unlimited.MaxReached);
    }

    [Fact]
    public void FormatLabel_UsesLocalizedUnitsAndCustomOverride()
    {
        var previous = Strings.Culture;
        try
        {
            foreach (string lang in new[] { "en", "tr", "de", "fr", "ru" })
            {
                Strings.Culture = CultureInfo.GetCultureInfo(lang);
                Assert.Equal(Strings.Get("SnoozeHour", 1), SnoozeService.FormatLabel(3600));
                Assert.Equal(Strings.Get("SnoozeMinute", 5), SnoozeService.FormatLabel(300));
                Assert.Equal(Strings.Get("SnoozeSecond", 45), SnoozeService.FormatLabel(45));
                Assert.Equal("Later", SnoozeService.FormatLabel(300, "  Later  "));
                Assert.False(string.IsNullOrWhiteSpace(SnoozeService.FormatLabel(3600)));
            }
        }
        finally
        {
            Strings.Culture = previous;
        }
    }
}

public class RendererLayoutTests
{
    private static int S(int value, float scale) => (int)Math.Round(value * scale);

    private static Rectangle Row(int width, int height, float scale)
    {
        int pad = S(15, scale);
        var card = new Rectangle(pad, pad, Math.Max(8, width - pad * 2), Math.Max(8, height - pad * 2));
        int rowWidth = Math.Max(S(40, scale), card.Width - S(40, scale));
        return new Rectangle(card.X + S(20, scale), card.Bottom - S(46, scale), rowWidth, S(34, scale));
    }

    private static PopupRenderer CreateRenderer(int width, int height, float scale, string buttonText = "OK")
    {
        var config = new PopupConfig
        {
            Theme = ThemeCatalog.ClassicMsn,
            ButtonText = buttonText,
            FontSizeButton = 16f,
        };
        return new PopupRenderer(config, null, new Size(width, height), scale);
    }

    private static List<PopupActionItem> Actions(params string[] labels) =>
        labels.Select(l => new PopupActionItem
        {
            Kind = ReminderActionKind.Url,
            Label = l,
            Target = "https://example.com",
            AccentColor = "#0078C7",
            Icon = "link",
        }).ToList();

    private static List<PopupSnoozeItem> Snoozes(params string[] labels) =>
        labels.Select((l, i) => new PopupSnoozeItem { Label = l, Seconds = i == 0 ? 300 : 3600 }).ToList();

    [Theory]
    [InlineData(320, 220, 0.75f)]
    [InlineData(448, 216, 1f)]
    [InlineData(560, 260, 1.25f)]
    [InlineData(720, 320, 1.5f)]
    [InlineData(900, 400, 2f)]
    public void Layout_AllRectsStayInsideRowPositiveAndNonOverlapping(int width, int height, float scale)
    {
        var renderer = CreateRenderer(width, height, scale);
        renderer.SetItems(
            Actions("OK", "Open website", "Run backup script", "Open report folder", "Snooze 10 min", "Close all"),
            Snoozes("5 min", "1 hour"));

        var row = Row(width, height, scale);
        int gap = S(6, scale);
        var hits = renderer.ActionHits;
        var snoozes = renderer.SnoozeHits;
        var overflow = renderer.OverflowHit;

        var rects = new List<Rectangle>();
        rects.AddRange(hits.Select(h => h.Rect));
        if (overflow != null) rects.Add(overflow.Rect);
        rects.AddRange(snoozes.Select(s => s.Rect));
        Assert.NotEmpty(rects);

        foreach (var r in rects)
        {
            Assert.True(r.Width > 0, $"Width must be positive: {r}");
            Assert.True(r.Height > 0, $"Height must be positive: {r}");
            Assert.True(r.Left >= row.Left, $"Left {r.Left} < row {row.Left}: {r}");
            Assert.True(r.Right <= row.Right, $"Right {r.Right} > row {row.Right}: {r}");
            Assert.Equal(row.Top, r.Top);
            Assert.Equal(row.Bottom, r.Bottom);
        }

        var ordered = rects.OrderBy(r => r.Left).ToList();
        for (int i = 1; i < ordered.Count; i++)
        {
            Assert.True(ordered[i].Left >= ordered[i - 1].Right,
                $"Overlap between {ordered[i - 1]} and {ordered[i]}");
            Assert.True(ordered[i].Left - ordered[i - 1].Right >= gap,
                $"Gap smaller than {gap} between {ordered[i - 1]} and {ordered[i]}");
        }

        Assert.Equal(Enumerable.Range(0, hits.Count), hits.Select(h => h.ActionIndex));
        Assert.Equal(Enumerable.Range(0, snoozes.Count), snoozes.Select(s => s.SnoozeIndex));
        if (overflow != null)
        {
            Assert.NotEmpty(overflow.HiddenActionIndices);
            Assert.Equal(Enumerable.Range(hits.Count, overflow.HiddenActionIndices.Count),
                overflow.HiddenActionIndices);
            Assert.Equal(6, hits.Count + overflow.HiddenActionIndices.Count);
        }
        else
        {
            Assert.Equal(6, hits.Count);
        }
    }

    [Fact]
    public void Layout_OverflowCollapsesTrailingActionsAndKeepsOverflowMenuItemMapping()
    {
        var renderer = CreateRenderer(448, 216, 1f);
        renderer.SetItems(
            Actions("One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight"),
            Snoozes("5 min", "1 hour"));

        var overflow = renderer.OverflowHit;
        Assert.NotNull(overflow);
        var hits = renderer.ActionHits;
        Assert.True(hits.Count < 8);
        Assert.Equal(Enumerable.Range(0, hits.Count), hits.Select(h => h.ActionIndex));
        Assert.Equal(Enumerable.Range(hits.Count, 8 - hits.Count), overflow!.HiddenActionIndices);
        Assert.Equal(8, hits.Count + overflow.HiddenActionIndices.Count);
        Assert.Equal(2, renderer.SnoozeHits.Count);
    }

    [Fact]
    public void Layout_ExtremelyNarrowRowShowsFittedOverflowOnly()
    {
        var renderer = CreateRenderer(100, 180, 1f);
        renderer.SetItems(Actions("One", "Two", "Three"), Snoozes("5 min", "1 hour"));

        var row = Row(100, 180, 1f);
        var overflow = renderer.OverflowHit;
        Assert.NotNull(overflow);
        Assert.Empty(renderer.ActionHits);
        Assert.Empty(renderer.SnoozeHits);
        Assert.Equal(3, overflow!.HiddenActionIndices.Count);
        Assert.True(overflow.Rect.Width > 0);
        Assert.True(overflow.Rect.Left >= row.Left);
        Assert.True(overflow.Rect.Right <= row.Right);
        Assert.Equal(row.Width, overflow.Rect.Width);
    }

    [Fact]
    public void Layout_NaturalWidthsFillRowWithoutOverflowWhenTheyFit()
    {
        var renderer = CreateRenderer(448, 216, 1f);
        renderer.SetItems(Actions("OK", "Cancel"), Snoozes("5 min"));

        var row = Row(448, 216, 1f);
        Assert.Null(renderer.OverflowHit);
        Assert.Equal(2, renderer.ActionHits.Count);
        var single = Assert.Single(renderer.SnoozeHits);
        Rectangle last = renderer.ActionHits.Count > 0 && renderer.SnoozeHits.Count > 0
            ? single.Rect
            : renderer.ActionHits[^1].Rect;
        Assert.Equal(row.Right, last.Right);
        Assert.Equal(2, renderer.ActionHits.Count);
        Assert.NotNull(single);
    }

    [Fact]
    public void Layout_LegacyPathKeepsSingleButtonAndLegacySnoozes()
    {
        var config = new PopupConfig { Theme = ThemeCatalog.ClassicMsn, ButtonText = "Open", FontSizeButton = 16f };
        var renderer = new PopupRenderer(config, null, new Size(448, 216), 1f)
        {
            ShowSnooze = true,
            SnoozeText = "5 min",
            SnoozeText2 = "1 hour",
        };

        var action = Assert.Single(renderer.ActionHits);
        Assert.Equal("Open", action.Action.Label);
        Assert.Equal(ReminderActionKind.Url, action.Action.Kind);
        Assert.Equal(2, renderer.SnoozeHits.Count);
        Assert.Null(renderer.OverflowHit);

        var emptyConfig = new PopupConfig { Theme = ThemeCatalog.ClassicMsn, ButtonText = "", FontSizeButton = 16f };
        var emptyRenderer = new PopupRenderer(emptyConfig, null, new Size(448, 216), 1f);
        var defaultAction = Assert.Single(emptyRenderer.ActionHits);
        Assert.Equal(ReminderActionKind.Close, defaultAction.Action.Kind);
        Assert.Equal(Strings.Get("DefaultButtonText"), defaultAction.Action.Label);
        Assert.Empty(emptyRenderer.SnoozeHits);
    }

    [Fact]
    public void Renderer_DoesNotExposeFixedButtonRect()
    {
        Assert.DoesNotContain(typeof(PopupRenderer)
            .GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static),
            m => m.Name == "ButtonRect");
    }
}

public class TagServiceTests
{
    private static (ReminderStore Store, Tag Tag1, Tag Tag2, Reminder R1, Reminder R2, Reminder R3, Reminder R4) BuildStore()
    {
        var tag1 = new Tag { Id = Guid.NewGuid(), Name = "Work", Color = "#112233" };
        var tag2 = new Tag { Id = Guid.NewGuid(), Name = "Home", Color = "#445566" };
        var r1 = new Reminder { Id = Guid.NewGuid(), Title = "R1", TagIds = new List<Guid> { tag1.Id } };
        var r2 = new Reminder { Id = Guid.NewGuid(), Title = "R2", TagIds = new List<Guid> { tag1.Id, tag2.Id } };
        var r3 = new Reminder { Id = Guid.NewGuid(), Title = "R3", TagIds = new List<Guid>() };
        var r4 = new Reminder { Id = Guid.NewGuid(), Title = "R4", TagIds = null! };
        var store = new ReminderStore
        {
            Tags = new List<Tag> { tag1, tag2 },
            Reminders = new List<Reminder> { r1, r2, r3, r4 },
        };
        return (store, tag1, tag2, r1, r2, r3, r4);
    }

    [Fact]
    public void Filter_SupportsAllMultiSelectUntaggedAndUnion()
    {
        var (store, tag1, tag2, r1, r2, r3, r4) = BuildStore();

        Assert.Equal(new[] { r1, r2, r3, r4 }, TagService.Filter(store, null, false));
        Assert.Equal(new[] { r1, r2, r3, r4 }, TagService.Filter(store, Array.Empty<Guid>(), false));
        Assert.Equal(new[] { r1, r2 }, TagService.Filter(store, new[] { tag1.Id }, false));
        Assert.Equal(new[] { r2 }, TagService.Filter(store, new[] { tag2.Id }, false));
        Assert.Equal(new[] { r1, r2 }, TagService.Filter(store, new[] { tag1.Id, tag2.Id }, false));
        Assert.Equal(new[] { r3, r4 }, TagService.Filter(store, null, true));
        Assert.Equal(new[] { r2, r3, r4 }, TagService.Filter(store, new[] { tag2.Id }, true));
        Assert.Equal(new[] { r1, r2, r3, r4 }, store.Reminders);
    }

    [Fact]
    public void TagsFor_AndHasAnyTag_RespectOrderAndValidity()
    {
        var (store, tag1, tag2, r1, r2, r3, _) = BuildStore();
        r2.TagIds.Add(Guid.NewGuid());

        Assert.Equal(new[] { "Work", "Home" }, TagService.TagsFor(store, r2).Select(t => t.Name));
        Assert.Same(tag1, Assert.Single(TagService.TagsFor(store, r1)));
        Assert.Empty(TagService.TagsFor(store, r3));
        Assert.Same(tag1, TagService.Find(store, tag1.Id));
        Assert.Null(TagService.Find(store, Guid.NewGuid()));
        Assert.True(TagService.ReminderHasAnyTag(r2, new[] { tag2.Id }));
        Assert.False(TagService.ReminderHasAnyTag(r3, new[] { tag1.Id }));
        Assert.False(TagService.ReminderHasAnyTag(new Reminder { TagIds = null! }, new[] { tag1.Id }));
    }

    [Fact]
    public void DeleteTag_RemovesTagAndCleansAllReferences()
    {
        var (store, tag1, tag2, r1, r2, r3, r4) = BuildStore();
        Assert.True(TagService.DeleteTag(store, tag1.Id));
        Assert.Equal(new[] { tag2 }, store.Tags);
        Assert.Empty(r1.TagIds!);
        Assert.Equal(new[] { tag2.Id }, r2.TagIds!);
        Assert.Empty(r3.TagIds!);
        Assert.Null(r4.TagIds);

        Assert.False(TagService.DeleteTag(store, tag1.Id));
        Assert.False(TagService.DeleteTag(new ReminderStore { Tags = null! }, tag1.Id));
    }

    [Fact]
    public void BulkApply_ClonesSnoozeAndAppearanceSettings()
    {
        var settings = new SnoozeSettings { UseGlobal = false, ButtonCount = 2, DurationSeconds = 15, Label = "Soon" };
        var reminder = new Reminder();
        TagService.ApplySnoozeSettings(reminder, settings);
        settings.ButtonCount = 0;
        settings.Label = "Changed";
        Assert.Equal(2, reminder.Snooze.ButtonCount);
        Assert.Equal("Soon", reminder.Snooze.Label);
        Assert.NotSame(settings, reminder.Snooze);

        var presetId = Guid.NewGuid();
        var emptyOverride = new AppearanceOverride();
        TagService.ApplyAppearance(reminder, presetId, emptyOverride, true);
        Assert.Equal(presetId, reminder.PresetId);
        Assert.Null(reminder.AppearanceOverride);
        Assert.True(reminder.UseGlobalColorsWithTheme);

        var local = new AppearanceOverride { Width = 520, Radius = 6 };
        TagService.ApplyAppearance(reminder, null, local, false);
        Assert.Null(reminder.PresetId);
        Assert.NotNull(reminder.AppearanceOverride);
        Assert.NotSame(local, reminder.AppearanceOverride);
        Assert.Equal(520, reminder.AppearanceOverride!.Width);
        Assert.Equal(6, reminder.AppearanceOverride.Radius);
        Assert.False(reminder.UseGlobalColorsWithTheme);

        local.Width = 999;
        Assert.Equal(520, reminder.AppearanceOverride.Width);
    }
}

public class TransferServiceTests
{
    private static ReminderStore BuildSourceStore(out PopupConfig config, out Guid sourceId, out Guid dependentId,
        out Guid tagId, out Guid presetId)
    {
        config = new PopupConfig
        {
            Language = "tr",
            Title = "Exported Title",
            Name = "Exported Name",
            Message = "Exported Message",
            ButtonText = "Go",
            Theme = ThemeCatalog.WindowsXp,
            Width = 512,
            Height = 240,
            Radius = 9,
            Position = "TopLeft",
            DisplaySeconds = 11,
            PlaySound = false,
        };
        tagId = Guid.NewGuid();
        presetId = Guid.NewGuid();
        sourceId = Guid.NewGuid();
        dependentId = Guid.NewGuid();
        var tag = new Tag { Id = tagId, Name = "Work", Color = "#123456", Icon = "star" };
        var preset = new ThemePreset
        {
            Id = presetId,
            Name = "MyPreset",
            Config = new PopupConfig { Theme = ThemeCatalog.Windows10, Width = 600, Height = 280, Radius = 12 },
            CreatedAt = new DateTime(2026, 1, 1, 10, 0, 0),
            UpdatedAt = new DateTime(2026, 1, 2, 10, 0, 0),
        };
        var source = new Reminder
        {
            Id = sourceId,
            Title = "Source",
            Name = "SourceName",
            Message = "SourceMessage",
            Kind = ScheduleKind.Daily,
            Times = new List<string> { "09:00", "10:30:15" },
            Days = new List<DayOfWeek> { DayOfWeek.Monday },
            Enabled = true,
            Actions = new List<ReminderAction>
            {
                new() { Id = Guid.NewGuid(), Kind = ReminderActionKind.Url, Label = "Open", Target = "https://example.com", Icon = "link", AccentColor = "#00FF00" },
                new() { Id = Guid.NewGuid(), Kind = ReminderActionKind.Program, Label = "Run", Target = "notepad.exe", Arguments = "/a" },
            },
            Snooze = new SnoozeSettings { UseGlobal = false, ButtonCount = 2, DurationSeconds = 45, Duration2Seconds = 90, Label = "A", Label2 = "B", MaxCount = 3 },
            TagIds = new List<Guid> { tagId },
            PresetId = presetId,
            TriggerCount = 7,
            SnoozeCount = 2,
            LastTriggeredAt = new DateTime(2026, 3, 1, 8, 0, 0),
        };
        var dependent = new Reminder
        {
            Id = dependentId,
            Title = "Dependent",
            Kind = ScheduleKind.Chained,
            Sources = new List<Guid> { sourceId },
            DelaySeconds = 30,
            SourceRule = ChainSourceRule.All,
        };
        var store = new ReminderStore
        {
            Reminders = new List<Reminder> { source, dependent },
            Tags = new List<Tag> { tag },
            Presets = new List<ThemePreset> { preset },
            SnoozeMinutes = 7,
            SnoozeMinutesSecondary = 21,
            Paused = true,
        };
        ReminderStoreManager.Normalize(store);
        return store;
    }

    [Fact]
    public void BuildExport_ContainsVersionedEnvelopeScopeAndData()
    {
        var store = BuildSourceStore(out var config, out _, out _, out _, out _);
        var result = TransferService.BuildExport(store, config, new ExportRequest
        {
            IncludeReminders = true,
            IncludePresets = true,
            IncludeTags = true,
            IncludeGlobalSettings = true,
        });
        var env = result.Envelope;
        Assert.Equal(ExportEnvelope.CurrentSchemaVersion, env.SchemaVersion);
        Assert.NotEqual(default, env.CreatedAt);
        Assert.False(string.IsNullOrWhiteSpace(env.AppVersion));
        Assert.True(env.Scope.IncludeReminders);
        Assert.True(env.Scope.IncludePresets);
        Assert.True(env.Scope.IncludeTags);
        Assert.True(env.Scope.IncludeGlobalSettings);
        Assert.Equal(2, env.Reminders.Count);
        Assert.Single(env.Presets);
        Assert.Single(env.Tags);
        Assert.NotNull(env.GlobalSettings);
        Assert.Equal(7, env.GlobalSettings!.SnoozeMinutes);
        Assert.Equal(21, env.GlobalSettings.SnoozeMinutesSecondary);
        Assert.True(env.GlobalSettings.Paused);
        Assert.Equal("Exported Title", env.GlobalSettings.Config.Title);

        string json = TransferService.Serialize(env);
        Assert.Contains("\"schemaVersion\"", json);
        Assert.Contains("\"actions\"", json);
        Assert.Contains("\"snooze\"", json);
        Assert.True(TransferService.TryParse(json, out var parsed, out var error));
        Assert.Equal(TransferErrorCode.None, error);
        Assert.Equal(env.Reminders.Count, parsed!.Reminders.Count);
    }

    [Fact]
    public void ExportImport_RoundtripPreservesAllData()
    {
        var store = BuildSourceStore(out var config, out var sourceId, out var dependentId, out var tagId, out var presetId);
        var export = TransferService.BuildExport(store, config, new ExportRequest
        {
            IncludeReminders = true,
            IncludePresets = true,
            IncludeTags = true,
            IncludeGlobalSettings = true,
        });
        string json = TransferService.Serialize(export.Envelope);

        var targetStore = new ReminderStore();
        var targetConfig = new PopupConfig();
        var imported = TransferService.ImportJson(targetStore, targetConfig, json);

        Assert.True(imported.Success);
        Assert.Equal(TransferErrorCode.None, imported.ErrorCode);
        Assert.Equal(2, imported.Summary.RemindersAdded);
        Assert.Equal(1, imported.Summary.PresetsAdded);
        Assert.Equal(1, imported.Summary.TagsAdded);
        Assert.True(imported.Summary.GlobalSettingsApplied);
        Assert.Equal(2, targetStore.Reminders.Count);

        var source = targetStore.Reminders.Single(r => r.Id == sourceId);
        Assert.Equal("Source", source.Title);
        Assert.Equal(2, source.Actions.Count);
        Assert.Equal(ReminderActionKind.Program, source.Actions[1].Kind);
        Assert.Equal("notepad.exe", source.Actions[1].Target);
        Assert.Equal("/a", source.Actions[1].Arguments);
        Assert.False(source.Snooze.UseGlobal);
        Assert.Equal(2, source.Snooze.ButtonCount);
        Assert.Equal(45, source.Snooze.DurationSeconds);
        Assert.Equal(90, source.Snooze.Duration2Seconds);
        Assert.Equal(3, source.Snooze.MaxCount);
        Assert.Equal("A", source.Snooze.Label);
        Assert.Equal("B", source.Snooze.Label2);
        Assert.Equal(new List<Guid> { tagId }, source.TagIds);
        Assert.Equal(presetId, source.PresetId);
        Assert.Equal(7, source.TriggerCount);
        Assert.Equal(2, source.SnoozeCount);
        // Tekrarlayan kayıtta dosyadaki eski an korunmaz; yoksa içe aktarınca hemen açılır.
        Assert.True(source.LastTriggeredAt > DateTime.Now.AddMinutes(-1));

        var dependent = targetStore.Reminders.Single(r => r.Id == dependentId);
        Assert.Equal(new List<Guid> { sourceId }, dependent.Sources);
        Assert.Equal(30, dependent.DelaySeconds);
        Assert.Equal(ChainSourceRule.All, dependent.SourceRule);

        Assert.Equal("MyPreset", targetStore.Presets.Single().Name);
        Assert.Equal(ThemeCatalog.Windows10, targetStore.Presets.Single().Config.Theme);
        Assert.Equal("Work", targetStore.Tags.Single().Name);
        Assert.Equal(7, targetStore.SnoozeMinutes);
        Assert.Equal(21, targetStore.SnoozeMinutesSecondary);
        Assert.True(targetStore.Paused);
        Assert.Equal("Exported Title", targetConfig.Title);
        Assert.Equal(ThemeCatalog.WindowsXp, targetConfig.Theme);
        Assert.Equal(512, targetConfig.Width);
    }

    [Fact]
    public void Export_SelectedReminderAddsDependenciesWhenEnabled()
    {
        var store = BuildSourceStore(out var config, out var sourceId, out var dependentId, out var tagId, out var presetId);
        var withDeps = TransferService.BuildExport(store, config, new ExportRequest
        {
            IncludeReminders = true,
            IncludePresets = false,
            IncludeTags = false,
            IncludeDependencies = true,
            SelectedReminderIds = new List<Guid> { dependentId },
        });
        Assert.Equal(2, withDeps.Envelope.Reminders.Count);
        Assert.Contains(withDeps.Envelope.Reminders, r => r.Id == sourceId);
        Assert.Contains(withDeps.Envelope.Reminders, r => r.Id == dependentId);
        Assert.Contains(sourceId, withDeps.Dependencies.AddedReminderIds);
        Assert.Contains(presetId, withDeps.Dependencies.AddedPresetIds);
        Assert.Contains(tagId, withDeps.Dependencies.AddedTagIds);
        Assert.Equal(presetId, withDeps.Envelope.Reminders.Single(r => r.Id == sourceId).PresetId);
        Assert.Equal(new List<Guid> { tagId }, withDeps.Envelope.Reminders.Single(r => r.Id == sourceId).TagIds);

        var withoutDeps = TransferService.BuildExport(store, config, new ExportRequest
        {
            IncludeReminders = true,
            IncludePresets = false,
            IncludeTags = false,
            IncludeDependencies = false,
            SelectedReminderIds = new List<Guid> { dependentId },
        });
        var onlyDependent = Assert.Single(withoutDeps.Envelope.Reminders);
        Assert.Equal(dependentId, onlyDependent.Id);
        Assert.Empty(onlyDependent.Sources);
        Assert.Empty(withoutDeps.Envelope.Presets);
        Assert.Empty(withoutDeps.Envelope.Tags);
        Assert.Contains(sourceId, withoutDeps.Dependencies.SkippedSourceRefs);
        Assert.False(withoutDeps.Dependencies.AddedAny);
    }

    [Fact]
    public void Export_TagFilterAndScopeOnlyFlows()
    {
        var store = BuildSourceStore(out var config, out var sourceId, out _, out var tagId, out var presetId);
        var tagged = TransferService.BuildExport(store, config, new ExportRequest
        {
            IncludeReminders = true,
            IncludeTags = false,
            IncludePresets = false,
            TagFilterId = tagId,
            IncludeDependencies = false,
        });
        var reminder = Assert.Single(tagged.Envelope.Reminders);
        Assert.Equal(sourceId, reminder.Id);
        Assert.Equal(tagId, tagged.Envelope.Scope.TagFilterId);
        Assert.Empty(reminder.TagIds);
        Assert.Null(reminder.PresetId);

        var presetsOnly = TransferService.BuildExport(store, config, new ExportRequest
        {
            IncludeReminders = false,
            IncludePresets = true,
            IncludeTags = false,
        });
        Assert.Empty(presetsOnly.Envelope.Reminders);
        Assert.Equal(presetId, Assert.Single(presetsOnly.Envelope.Presets).Id);
        Assert.Empty(presetsOnly.Envelope.Tags);
        Assert.Null(presetsOnly.Envelope.GlobalSettings);

        var tagsOnly = TransferService.BuildExport(store, config, new ExportRequest
        {
            IncludeReminders = false,
            IncludePresets = false,
            IncludeTags = true,
        });
        Assert.Empty(tagsOnly.Envelope.Reminders);
        Assert.Empty(tagsOnly.Envelope.Presets);
        Assert.Equal(tagId, Assert.Single(tagsOnly.Envelope.Tags).Id);
    }

    private static (ReminderStore Store, PopupConfig Config, Guid SourceId, Guid DependentId, Guid TagId, Guid PresetId)
        BuildCollisionTargets(Guid sourceId, Guid dependentId, Guid tagId, Guid presetId)
    {
        var config = new PopupConfig();
        var targetStore = new ReminderStore
        {
            Tags = new List<Tag> { new() { Id = tagId, Name = "OldTag", Color = "#000000", Icon = "" } },
            Presets = new List<ThemePreset>
            {
                new()
                {
                    Id = presetId,
                    Name = "OldPreset",
                    Config = new PopupConfig { Theme = ThemeCatalog.ClassicMsn, Width = 448, Height = 216 },
                },
            },
            Reminders = new List<Reminder>
            {
                new()
                {
                    Id = sourceId,
                    Title = "OldSource",
                    TriggerCount = 9,
                    SnoozeCount = 4,
                    Completed = true,
                    Kind = ScheduleKind.OneTime,
                    OneTimeAt = new DateTime(2026, 1, 1, 12, 0, 0),
                    SatisfiedSources = new Dictionary<Guid, DateTime> { [dependentId] = new DateTime(2026, 1, 1, 11, 0, 0) },
                    PendingTriggers = new List<PendingTrigger>
                    {
                        new() { Id = Guid.NewGuid(), DueAt = new DateTime(2026, 1, 1, 12, 0, 10), SourceId = dependentId },
                    },
                },
                new() { Id = dependentId, Title = "OldDependent", Kind = ScheduleKind.Daily },
            },
        };
        ReminderStoreManager.Normalize(targetStore);
        return (targetStore, config, sourceId, dependentId, tagId, presetId);
    }

    [Fact]
    public void Import_NewCopyRemapsAllCollidingIdsAndReferences()
    {
        var sourceStore = BuildSourceStore(out var config, out var sourceId, out var dependentId, out var tagId, out var presetId);
        var export = TransferService.BuildExport(sourceStore, config, new ExportRequest
        {
            IncludeReminders = true,
            IncludePresets = true,
            IncludeTags = true,
        });
        var (targetStore, targetConfig, _, _, _, _) = BuildCollisionTargets(sourceId, dependentId, tagId, presetId);
        var existingIds = targetStore.Reminders.Select(r => r.Id).ToHashSet();

        var result = TransferService.ApplyImport(targetStore, targetConfig, export.Envelope,
            new ImportOptions { CollisionPolicy = ImportCollisionPolicy.NewCopy });

        Assert.True(result.Success);
        var summary = result.Summary;
        Assert.Equal(2, summary.RemindersAdded);
        Assert.Equal(0, summary.RemindersUpdated);
        Assert.Equal(0, summary.RemindersReplaced);
        Assert.Equal(1, summary.PresetsAdded);
        Assert.Equal(1, summary.TagsAdded);
        Assert.Equal(2, summary.ReminderIdMap.Count);
        Assert.NotEqual(sourceId, summary.ReminderIdMap[sourceId]);
        Assert.NotEqual(dependentId, summary.ReminderIdMap[dependentId]);
        Assert.NotEqual(tagId, summary.TagIdMap[tagId]);
        Assert.NotEqual(presetId, summary.PresetIdMap[presetId]);

        Assert.Equal(4, targetStore.Reminders.Count);
        Assert.Equal("OldSource", targetStore.Reminders.Single(r => r.Id == sourceId).Title);
        Assert.Equal("OldDependent", targetStore.Reminders.Single(r => r.Id == dependentId).Title);
        Assert.Equal("OldTag", targetStore.Tags.Single(t => t.Id == tagId).Name);
        Assert.Equal("OldPreset", targetStore.Presets.Single(p => p.Id == presetId).Name);

        Guid newSourceId = summary.ReminderIdMap[sourceId];
        Guid newDependentId = summary.ReminderIdMap[dependentId];
        var importedSource = targetStore.Reminders.Single(r => r.Id == newSourceId);
        var importedDependent = targetStore.Reminders.Single(r => r.Id == newDependentId);
        Assert.Equal("Source", importedSource.Title);
        Assert.Equal(summary.TagIdMap[tagId], Assert.Single(importedSource.TagIds));
        Assert.Equal(summary.PresetIdMap[presetId], importedSource.PresetId);
        Assert.Equal(new List<Guid> { newSourceId }, importedDependent.Sources);
        Assert.DoesNotContain(newSourceId, existingIds);

        Assert.Equal(2, targetStore.Tags.Count);
        Assert.Equal(2, targetStore.Presets.Count);
        Assert.Equal("Work", targetStore.Tags.Single(t => t.Id == summary.TagIdMap[tagId]).Name);
        Assert.Equal("MyPreset", targetStore.Presets.Single(p => p.Id == summary.PresetIdMap[presetId]).Name);
    }

    [Fact]
    public void Import_MergeUpdatesDefinitionsButKeepsExistingRuntimeState()
    {
        var sourceStore = BuildSourceStore(out var config, out var sourceId, out var dependentId, out var tagId, out var presetId);
        var export = TransferService.BuildExport(sourceStore, config, new ExportRequest
        {
            IncludeReminders = true,
            IncludePresets = true,
            IncludeTags = true,
        });
        var (targetStore, targetConfig, _, _, _, _) = BuildCollisionTargets(sourceId, dependentId, tagId, presetId);
        var oldDependentId = dependentId;
        targetStore.Reminders.RemoveAll(r => r.Id == oldDependentId);
        ReminderStoreManager.Normalize(targetStore);

        var result = TransferService.ApplyImport(targetStore, targetConfig, export.Envelope,
            new ImportOptions { CollisionPolicy = ImportCollisionPolicy.Merge });

        Assert.True(result.Success);
        Assert.Equal(1, result.Summary.RemindersUpdated);
        Assert.Equal(1, result.Summary.RemindersAdded);
        Assert.Equal(1, result.Summary.TagsUpdated);
        Assert.Equal(1, result.Summary.PresetsUpdated);
        Assert.Equal(2, targetStore.Reminders.Count);

        var merged = targetStore.Reminders.Single(r => r.Id == sourceId);
        Assert.Equal("Source", merged.Title);
        Assert.Equal(ScheduleKind.Daily, merged.Kind);
        Assert.Equal(2, merged.Actions.Count);
        Assert.Equal("Open", merged.Actions[0].Label);
        Assert.Equal(presetId, merged.PresetId);
        Assert.Equal(new List<Guid> { tagId }, merged.TagIds);
        Assert.Equal(9, merged.TriggerCount);
        Assert.Equal(4, merged.SnoozeCount);
        Assert.False(merged.Completed); // zamanlama değişti: eski kuralın tamamlanmışlığı taşınmaz
        Assert.Null(merged.OneTimeAt); // tanım alanı: içe aktarılan Daily kuralıyla gelir
        Assert.NotNull(merged.PendingTriggers);

        var importedDependent = targetStore.Reminders.Single(r => r.Id == dependentId);
        Assert.Equal(new List<Guid> { sourceId }, importedDependent.Sources);

        Assert.Equal("Work", targetStore.Tags.Single(t => t.Id == tagId).Name);
        Assert.Equal("#123456", targetStore.Tags.Single(t => t.Id == tagId).Color);
        Assert.Equal("MyPreset", targetStore.Presets.Single(p => p.Id == presetId).Name);
        Assert.Equal(ThemeCatalog.Windows10, targetStore.Presets.Single(p => p.Id == presetId).Config.Theme);
    }

    [Fact]
    public void Import_ReplaceOverwritesCollidingRecords()
    {
        var sourceStore = BuildSourceStore(out var config, out var sourceId, out var dependentId, out var tagId, out var presetId);
        var export = TransferService.BuildExport(sourceStore, config, new ExportRequest
        {
            IncludeReminders = true,
            IncludePresets = true,
            IncludeTags = true,
        });
        var (targetStore, targetConfig, _, _, _, _) = BuildCollisionTargets(sourceId, dependentId, tagId, presetId);
        targetStore.Reminders.RemoveAll(r => r.Id == dependentId);
        ReminderStoreManager.Normalize(targetStore);

        var result = TransferService.ApplyImport(targetStore, targetConfig, export.Envelope,
            new ImportOptions { CollisionPolicy = ImportCollisionPolicy.Replace });

        Assert.True(result.Success);
        Assert.Equal(1, result.Summary.RemindersReplaced);
        Assert.Equal(1, result.Summary.RemindersAdded);
        Assert.Equal(1, result.Summary.TagsReplaced);
        Assert.Equal(1, result.Summary.PresetsReplaced);
        Assert.Equal(2, targetStore.Reminders.Count);
        Assert.Equal("Source", targetStore.Reminders.Single(r => r.Id == sourceId).Title);
        var replacedSource = targetStore.Reminders.Single(r => r.Id == sourceId);
        Assert.Equal(7, replacedSource.TriggerCount);
        Assert.Equal(2, replacedSource.SnoozeCount);
        Assert.False(replacedSource.Completed);
        Assert.Null(replacedSource.OneTimeAt);
        Assert.Equal(ScheduleKind.Daily, replacedSource.Kind);
        Assert.Equal("Work", targetStore.Tags.Single(t => t.Id == tagId).Name);
        Assert.Equal("MyPreset", targetStore.Presets.Single(p => p.Id == presetId).Name);
        Assert.Single(targetStore.Tags);
        Assert.Single(targetStore.Presets);
    }

    [Fact]
    public void Import_InvalidInputsFailAtomicallyAndKeepExistingData()
    {
        var targetStore = new ReminderStore
        {
            Reminders = new List<Reminder> { new() { Id = Guid.NewGuid(), Title = "Keep", Kind = ScheduleKind.Daily, Times = new List<string> { "08:00" } } },
            Tags = new List<Tag> { new() { Id = Guid.NewGuid(), Name = "KeepTag" } },
            Presets = new List<ThemePreset> { new() { Id = Guid.NewGuid(), Name = "KeepPreset", Config = new PopupConfig() } },
            SnoozeMinutes = 15,
            SnoozeMinutesSecondary = 30,
            Paused = true,
        };
        ReminderStoreManager.Normalize(targetStore);
        var targetConfig = new PopupConfig { Title = "KeepConfig", Theme = ThemeCatalog.Windows7, Width = 444 };
        string storeSnapshot = ReminderStoreManager.Serialize(targetStore);
        string configSnapshot = $"{targetConfig.Title}|{targetConfig.Theme}|{targetConfig.Width}";

        void AssertUnchanged()
        {
            Assert.Equal(storeSnapshot, ReminderStoreManager.Serialize(targetStore));
            Assert.Equal(configSnapshot, $"{targetConfig.Title}|{targetConfig.Theme}|{targetConfig.Width}");
        }

        var invalidJson = TransferService.ImportJson(targetStore, targetConfig, "{ not json");
        Assert.False(invalidJson.Success);
        Assert.Equal(TransferErrorCode.InvalidJson, invalidJson.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(invalidJson.ErrorMessage));
        AssertUnchanged();

        var blank = TransferService.ImportJson(targetStore, targetConfig, "   ");
        Assert.Equal(TransferErrorCode.InvalidJson, blank.ErrorCode);
        AssertUnchanged();

        var version = new ExportEnvelope { SchemaVersion = 99, Scope = new ExportScopeInfo() };
        var unsupported = TransferService.ApplyImport(targetStore, targetConfig, version);
        Assert.Equal(TransferErrorCode.UnsupportedVersion, unsupported.ErrorCode);
        AssertUnchanged();

        var invalidEnvelope = new ExportEnvelope { SchemaVersion = 1, Scope = null! };
        Assert.Equal(TransferErrorCode.InvalidEnvelope,
            TransferService.ApplyImport(targetStore, targetConfig, invalidEnvelope).ErrorCode);
        AssertUnchanged();

        Guid dupId = Guid.NewGuid();
        var duplicateReminders = new ExportEnvelope
        {
            SchemaVersion = 1,
            Scope = new ExportScopeInfo(),
            Reminders = new List<Reminder>
            {
                new() { Id = dupId, Title = "One" },
                new() { Id = dupId, Title = "Two" },
            },
        };
        Assert.Equal(TransferErrorCode.InvalidReminder,
            TransferService.ApplyImport(targetStore, targetConfig, duplicateReminders).ErrorCode);
        AssertUnchanged();

        var emptyReminderId = new ExportEnvelope
        {
            SchemaVersion = 1,
            Scope = new ExportScopeInfo(),
            Reminders = new List<Reminder> { new() { Id = Guid.Empty } },
        };
        Assert.Equal(TransferErrorCode.InvalidReminder,
            TransferService.ApplyImport(targetStore, targetConfig, emptyReminderId).ErrorCode);
        AssertUnchanged();

        Guid dupPresetId = Guid.NewGuid();
        var duplicatePresets = new ExportEnvelope
        {
            SchemaVersion = 1,
            Scope = new ExportScopeInfo(),
            Presets = new List<ThemePreset>
            {
                new() { Id = dupPresetId, Name = "A", Config = new PopupConfig() },
                new() { Id = dupPresetId, Name = "B", Config = new PopupConfig() },
            },
        };
        Assert.Equal(TransferErrorCode.InvalidPreset,
            TransferService.ApplyImport(targetStore, targetConfig, duplicatePresets).ErrorCode);
        AssertUnchanged();

        var missingPresetConfig = new ExportEnvelope
        {
            SchemaVersion = 1,
            Scope = new ExportScopeInfo(),
            Presets = new List<ThemePreset> { new() { Id = Guid.NewGuid(), Name = "A", Config = null! } },
        };
        Assert.Equal(TransferErrorCode.InvalidPreset,
            TransferService.ApplyImport(targetStore, targetConfig, missingPresetConfig).ErrorCode);
        AssertUnchanged();

        Guid dupTagId = Guid.NewGuid();
        var duplicateTags = new ExportEnvelope
        {
            SchemaVersion = 1,
            Scope = new ExportScopeInfo(),
            Tags = new List<Tag>
            {
                new() { Id = dupTagId, Name = "A" },
                new() { Id = dupTagId, Name = "B" },
            },
        };
        Assert.Equal(TransferErrorCode.InvalidTag,
            TransferService.ApplyImport(targetStore, targetConfig, duplicateTags).ErrorCode);
        AssertUnchanged();

        var validOptions = new ExportEnvelope { SchemaVersion = 1, Scope = new ExportScopeInfo() };
        Assert.Equal(TransferErrorCode.InvalidOptions,
            TransferService.ApplyImport(targetStore, targetConfig, validOptions,
                new ImportOptions { CollisionPolicy = (ImportCollisionPolicy)99 }).ErrorCode);
        AssertUnchanged();

        Assert.Null(TransferService.ApplyImport(null!, targetConfig, validOptions).ErrorCode == TransferErrorCode.None
            ? null
            : null);
        Assert.False(TransferService.ApplyImport(null!, targetConfig, validOptions).Success);
        AssertUnchanged();
    }

    [Fact]
    public void Import_NormalizesImportedDataAndLegacyActions()
    {
        var targetStore = new ReminderStore();
        var targetConfig = new PopupConfig();
        Guid reminderId = Guid.NewGuid();
        var envelope = new ExportEnvelope
        {
            SchemaVersion = 1,
            Scope = new ExportScopeInfo(),
            Reminders = new List<Reminder>
            {
                new()
                {
                    Id = reminderId,
                    Title = "Legacy",
                    ButtonText = "Open",
                    ActionUrl = "https://example.com",
                    Actions = new List<ReminderAction>(),
                    Snooze = new SnoozeSettings
                    {
                        UseGlobal = false,
                        ButtonCount = 7,
                        DurationSeconds = -10,
                        Duration2Seconds = int.MaxValue,
                        MaxCount = -4,
                        Label = "  A  ",
                    },
                    TagIds = new List<Guid> { Guid.NewGuid(), Guid.Empty },
                    Kind = ScheduleKind.Interval,
                    IntervalMinutes = 5,
                    IntervalSeconds = 0,
                },
            },
        };

        var result = TransferService.ApplyImport(targetStore, targetConfig, envelope);
        Assert.True(result.Success);
        var imported = Assert.Single(targetStore.Reminders);
        Assert.Equal(reminderId, imported.Id);
        Assert.Single(imported.Actions);
        Assert.Equal(ReminderActionKind.Url, imported.Actions[0].Kind);
        Assert.Equal("https://example.com", imported.Actions[0].Target);
        Assert.Equal("Open", imported.Actions[0].Label);
        Assert.Equal(2, imported.Snooze.ButtonCount);
        Assert.Equal(0, imported.Snooze.DurationSeconds);
        Assert.Equal(ReminderSchedule.MaxDelaySeconds, imported.Snooze.Duration2Seconds);
        Assert.Equal(0, imported.Snooze.MaxCount);
        Assert.Equal("A", imported.Snooze.Label);
        Assert.Empty(imported.TagIds);
        Assert.Equal(300, imported.IntervalSeconds);
        Assert.Equal(5, imported.IntervalMinutes);
    }

    [Fact]
    public void TransferErrors_AreLocalizedInAllFiveLanguages()
    {
        var previous = Strings.Culture;
        var codes = Enum.GetValues<TransferErrorCode>().Where(c => c != TransferErrorCode.None);
        try
        {
            foreach (string lang in new[] { "en", "tr", "de", "fr", "ru" })
            {
                Strings.Culture = CultureInfo.GetCultureInfo(lang);
                foreach (var code in codes)
                {
                    string message = TransferService.GetErrorMessage(code);
                    Assert.False(string.IsNullOrWhiteSpace(message), $"{lang}:{code}");
                    Assert.NotEqual(code.ToString(), message);
                    Assert.DoesNotContain("TransferError_", message);
                }
                var failure = ImportResult.Fail(TransferErrorCode.InvalidJson);
                Assert.False(failure.Success);
                Assert.Equal(failure.ErrorMessage, TransferService.GetErrorMessage(TransferErrorCode.InvalidJson));
            }
        }
        finally
        {
            Strings.Culture = previous;
        }
    }
}

public class LegacyNormalizationTests
{
    [Fact]
    public void Deserialize_LegacyUrlReminderConvertsToFirstAction()
    {
        Guid id = Guid.NewGuid();
        string json = $$"""
        {
          "reminders": [
            {
              "id": "{{id}}",
              "title": "Eski",
              "buttonText": "Aç",
              "actionUrl": "https://example.com",
              "kind": "oneTime",
              "enabled": true
            }
          ]
        }
        """;

        var store = ReminderStoreManager.Deserialize(json);
        var reminder = Assert.Single(store.Reminders);
        var action = Assert.Single(reminder.Actions);
        Assert.Equal(ReminderActionKind.Url, action.Kind);
        Assert.Equal("Aç", action.Label);
        Assert.Equal("https://example.com", action.Target);
        Assert.Equal("Aç", reminder.ButtonText);
        Assert.Equal("https://example.com", reminder.ActionUrl);
        Assert.True(reminder.Snooze.UseGlobal);
        Assert.Equal(1, reminder.Snooze.ButtonCount);
        Assert.Equal(0, reminder.Snooze.MaxCount);
        Assert.Empty(reminder.TagIds);
        Assert.Empty(store.Tags);
        Assert.NotNull(store.Presets);
    }

    [Fact]
    public void Deserialize_LegacyEmptyUrlReminderConvertsToCloseAction()
    {
        Guid id = Guid.NewGuid();
        string json = $$"""
        {
          "reminders": [
            {
              "id": "{{id}}",
              "title": "Eski",
              "buttonText": "Tamam",
              "actionUrl": "",
              "kind": "oneTime"
            }
          ]
        }
        """;

        var store = ReminderStoreManager.Deserialize(json);
        var action = Assert.Single(store.Reminders.Single().Actions);
        Assert.Equal(ReminderActionKind.Close, action.Kind);
        Assert.Equal("Tamam", action.Label);
        Assert.Equal(string.Empty, action.Target);
        Assert.Equal(string.Empty, store.Reminders.Single().ActionUrl);
    }

    [Fact]
    public void Deserialize_LegacyBlankButtonUsesLocalizedDefault()
    {
        Guid id = Guid.NewGuid();
        string json = $$"""
        {
          "reminders": [
            {
              "id": "{{id}}",
              "title": "Eski",
              "buttonText": "  ",
              "actionUrl": "",
              "kind": "oneTime"
            }
          ]
        }
        """;
        var store = ReminderStoreManager.Deserialize(json);
        var reminder = Assert.Single(store.Reminders);
        Assert.Equal(Strings.Get("DefaultButtonText"), Assert.Single(reminder.Actions).Label);
        Assert.Equal(Strings.Get("DefaultButtonText"), reminder.ButtonText);
    }

    [Fact]
    public void Normalize_TrimsAndRepairsActionsSnoozeAndTags()
    {
        var tagId = Guid.NewGuid();
        Guid sharedActionId = Guid.NewGuid();
        var reminder = new Reminder
        {
            Id = Guid.NewGuid(),
            TagIds = new List<Guid> { tagId, tagId, Guid.NewGuid(), Guid.Empty },
            Actions = new List<ReminderAction>
            {
                null!,
                new ReminderAction
                {
                    Id = Guid.Empty,
                    Kind = (ReminderActionKind)99,
                    Label = "  A  ",
                    Target = "  https://x  ",
                    Arguments = " arg ",
                    AccentColor = "not-a-color",
                    Icon = " star ",
                    SnoozeSeconds = 0,
                },
                new ReminderAction
                {
                    Id = sharedActionId,
                    Kind = ReminderActionKind.Program,
                    Label = "B",
                    Target = "cmd.exe",
                    AccentColor = "#ABCDEF",
                    SnoozeSeconds = int.MaxValue,
                },
                new ReminderAction
                {
                    Id = sharedActionId,
                    Kind = ReminderActionKind.FileOrFolder,
                    Label = "C",
                    Target = "C:\\temp",
                },
            },
            Snooze = new SnoozeSettings
            {
                UseGlobal = false,
                ButtonCount = 9,
                DurationSeconds = -1,
                Duration2Seconds = int.MaxValue,
                MaxCount = -5,
                Label = "  Soon  ",
                Label2 = "  Later  ",
            },
        };
        var store = new ReminderStore
        {
            Reminders = new List<Reminder> { reminder },
            Tags = new List<Tag>
            {
                new() { Id = tagId, Name = "  Work  ", Color = "bad", Icon = " tag " },
                new() { Id = Guid.Empty, Name = "  ", Color = "#112233" },
            },
        };

        ReminderStoreManager.Normalize(store);

        Assert.Equal(3, reminder.Actions.Count);
        Assert.All(reminder.Actions, a => Assert.NotEqual(Guid.Empty, a.Id));
        Assert.Equal(3, reminder.Actions.Select(a => a.Id).Distinct().Count());
        Assert.Equal(ReminderActionKind.Close, reminder.Actions[0].Kind);
        Assert.Equal("A", reminder.Actions[0].Label);
        Assert.Equal("https://x", reminder.Actions[0].Target);
        Assert.Equal("arg", reminder.Actions[0].Arguments);
        Assert.Equal(string.Empty, reminder.Actions[0].AccentColor);
        Assert.Equal("star", reminder.Actions[0].Icon);
        Assert.Equal(300, reminder.Actions[0].SnoozeSeconds);
        Assert.Equal("#ABCDEF", reminder.Actions[1].AccentColor);
        Assert.Equal(ReminderSchedule.MaxDelaySeconds, reminder.Actions[1].SnoozeSeconds);
        Assert.Equal("A", reminder.ButtonText);
        Assert.Equal(string.Empty, reminder.ActionUrl);

        Assert.Equal(2, reminder.Snooze.ButtonCount);
        Assert.Equal(0, reminder.Snooze.DurationSeconds);
        Assert.Equal(ReminderSchedule.MaxDelaySeconds, reminder.Snooze.Duration2Seconds);
        Assert.Equal(0, reminder.Snooze.MaxCount);
        Assert.Equal("Soon", reminder.Snooze.Label);
        Assert.Equal("Later", reminder.Snooze.Label2);

        Assert.Equal(new List<Guid> { tagId }, reminder.TagIds);
        Assert.Equal("Work", store.Tags[0].Name);
        Assert.Equal("#0078C7", store.Tags[0].Color);
        Assert.Equal("tag", store.Tags[0].Icon);
        Assert.Equal(Strings.Get("Tag_Untitled"), store.Tags[1].Name);
        Assert.NotEqual(Guid.Empty, store.Tags[1].Id);
    }

    [Fact]
    public void Roundtrip_PreservesActionsSnoozeAndTags()
    {
        var tagId = Guid.NewGuid();
        var store = new ReminderStore
        {
            Tags = new List<Tag> { new() { Id = tagId, Name = "Work", Color = "#123456", Icon = "star" } },
            Reminders = new List<Reminder>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Title = "Roundtrip",
                    Kind = ScheduleKind.Interval,
                    IntervalSeconds = 90,
                    Actions = new List<ReminderAction>
                    {
                        new() { Kind = ReminderActionKind.Url, Label = "Site", Target = "https://example.com", AccentColor = "#00AA00", Icon = "link" },
                        new() { Kind = ReminderActionKind.Snooze, Label = "Later", SnoozeSeconds = 42 },
                        new() { Kind = ReminderActionKind.CloseAll, Label = "All" },
                    },
                    Snooze = new SnoozeSettings
                    {
                        UseGlobal = false,
                        ButtonCount = 2,
                        DurationSeconds = 15,
                        Duration2Seconds = 30,
                        Label = "15s",
                        Label2 = "30s",
                        MaxCount = 4,
                    },
                    TagIds = new List<Guid> { tagId },
                    SnoozeCount = 1,
                },
            },
        };

        var reloaded = ReminderStoreManager.Deserialize(ReminderStoreManager.Serialize(store));
        var reminder = Assert.Single(reloaded.Reminders);
        Assert.Equal(3, reminder.Actions.Count);
        Assert.Equal(ReminderActionKind.Url, reminder.Actions[0].Kind);
        Assert.Equal("Site", reminder.Actions[0].Label);
        Assert.Equal("#00AA00", reminder.Actions[0].AccentColor);
        Assert.Equal("link", reminder.Actions[0].Icon);
        Assert.Equal(ReminderActionKind.Snooze, reminder.Actions[1].Kind);
        Assert.Equal(42, reminder.Actions[1].SnoozeSeconds);
        Assert.Equal(ReminderActionKind.CloseAll, reminder.Actions[2].Kind);
        Assert.False(reminder.Snooze.UseGlobal);
        Assert.Equal(2, reminder.Snooze.ButtonCount);
        Assert.Equal(15, reminder.Snooze.DurationSeconds);
        Assert.Equal(30, reminder.Snooze.Duration2Seconds);
        Assert.Equal("15s", reminder.Snooze.Label);
        Assert.Equal("30s", reminder.Snooze.Label2);
        Assert.Equal(4, reminder.Snooze.MaxCount);
        Assert.Equal(new List<Guid> { tagId }, reminder.TagIds);
        Assert.Equal("Work", Assert.Single(reloaded.Tags).Name);
        Assert.Equal("star", reloaded.Tags[0].Icon);
        Assert.Equal(1, reminder.SnoozeCount);
    }
}

public class ResolveForDisplayTests
{
    [Fact]
    public void ResolveForDisplay_ResolvesContentActionsAndSnoozeWithoutMutatingSource()
    {
        var tag = new Tag { Id = Guid.NewGuid(), Name = "Work" };
        var store = new ReminderStore
        {
            Tags = new List<Tag> { tag },
            SnoozeMinutes = 5,
            SnoozeMinutesSecondary = 60,
        };
        var global = new PopupConfig { Theme = ThemeCatalog.WindowsXp, ColorPrimary = "#111111", Width = 500 };
        var reminder = new Reminder
        {
            Title = "Hi {title}",
            Name = "{name}",
            Message = "At {time:seconds} tags {tags}",
            Actions = new List<ReminderAction>
            {
                new() { Kind = ReminderActionKind.Url, Label = "Open {title}", Target = "https://example.com/{triggerCount}", Arguments = "{snoozeCount}" },
                new() { Kind = ReminderActionKind.Program, Label = "", Target = "run.exe" },
            },
            Snooze = new SnoozeSettings
            {
                UseGlobal = false,
                ButtonCount = 2,
                DurationSeconds = 30,
                Duration2Seconds = 120,
                Label = "Wait {triggerCount}",
                Label2 = "",
                MaxCount = 2,
            },
            TagIds = new List<Guid> { tag.Id },
            TriggerCount = 3,
            SnoozeCount = 1,
        };
        var context = new PlaceholderContext
        {
            Now = new DateTime(2026, 12, 25, 14, 5, 9),
            Title = "World",
            Name = "Bob",
            Tags = new[] { "Work" },
            TriggerCount = 3,
            SnoozeCount = 1,
            Culture = CultureInfo.InvariantCulture,
        };

        var resolved = PopupConfigResolver.ResolveForDisplay(global, reminder, store, context);

        Assert.Equal("Hi World", resolved.Config.Title);
        Assert.Equal("Bob", resolved.Config.Name);
        Assert.Equal("At 14:05:09 tags Work", resolved.Config.Message);
        Assert.Equal(ThemeCatalog.WindowsXp, resolved.Config.Theme);
        Assert.Equal(500, resolved.Config.Width);
        Assert.Equal(2, resolved.Actions.Count);
        Assert.Equal("Open World", resolved.Actions[0].Label);
        Assert.Equal("https://example.com/3", resolved.Actions[0].Target);
        Assert.Equal("1", resolved.Actions[0].Arguments);
        Assert.Equal(Strings.Get("Action_DefaultProgram"), resolved.Actions[1].Label);
        Assert.Equal(2, resolved.Snoozes.Count);
        Assert.Equal(30, resolved.Snoozes[0].Seconds);
        Assert.Equal("Wait 3", resolved.Snoozes[0].Label);
        Assert.Equal(120, resolved.Snoozes[1].Seconds);
        Assert.False(resolved.UseGlobalSnooze);
        Assert.Equal(2, resolved.MaxSnoozeCount);
        Assert.Empty(resolved.UnknownPlaceholders);

        // Kaynak nesneler ve global ayarlar değişmeden kalır.
        Assert.Equal("Hi {title}", reminder.Title);
        Assert.Equal("Open {title}", reminder.Actions[0].Label);
        Assert.Equal("#111111", global.ColorPrimary);
        Assert.Equal(500, global.Width);
        Assert.Equal("World", context.Title);
    }

    [Fact]
    public void ResolveForDisplay_LegacyFieldsConvertToSingleAction()
    {
        var store = new ReminderStore { SnoozeMinutes = 5, SnoozeMinutesSecondary = 0 };
        var global = new PopupConfig();

        var urlReminder = new Reminder { ButtonText = "Visit", ActionUrl = "https://legacy" };
        var urlResolved = PopupConfigResolver.ResolveForDisplay(global, urlReminder, store);
        var urlAction = Assert.Single(urlResolved.Actions);
        Assert.Equal(ReminderActionKind.Url, urlAction.Kind);
        Assert.Equal("Visit", urlAction.Label);
        Assert.Equal("https://legacy", urlAction.Target);
        Assert.Single(urlResolved.Snoozes);

        var closeReminder = new Reminder { ButtonText = "Done", ActionUrl = "" };
        var closeResolved = PopupConfigResolver.ResolveForDisplay(global, closeReminder, store);
        var closeAction = Assert.Single(closeResolved.Actions);
        Assert.Equal(ReminderActionKind.Close, closeAction.Kind);
        Assert.Equal("Done", closeAction.Label);
        Assert.Equal(string.Empty, closeAction.Target);

        var blankReminder = new Reminder { ButtonText = "  ", ActionUrl = "  " };
        var blankResolved = PopupConfigResolver.ResolveForDisplay(global, blankReminder, store);
        Assert.Equal(ReminderActionKind.Close, Assert.Single(blankResolved.Actions).Kind);
        Assert.Equal(Strings.Get("DefaultButtonText"), blankResolved.Actions[0].Label);
    }

    [Fact]
    public void ResolveForDisplay_CollectsUnknownPlaceholdersAndPreservesThem()
    {
        var store = new ReminderStore();
        var reminder = new Reminder
        {
            Title = "{title}",
            Message = "Bad {missing} {title}",
            Actions = new List<ReminderAction>
            {
                new() { Kind = ReminderActionKind.Url, Label = "Go {badLabel}", Target = "/x/{badTarget}", Arguments = "{badArg}" },
            },
            Snooze = new SnoozeSettings { UseGlobal = false, ButtonCount = 1, DurationSeconds = 60, Label = "Wait {badSnooze}" },
        };
        var context = new PlaceholderContext
        {
            Title = "T",
            Now = new DateTime(2026, 1, 1, 12, 0, 0),
        };

        var resolved = PopupConfigResolver.ResolveForDisplay(new PopupConfig(), reminder, store, context);

        Assert.Equal("Bad {missing} T", resolved.Config.Message);
        Assert.Equal("Go {badLabel}", resolved.Actions[0].Label);
        Assert.Equal("/x/{badTarget}", resolved.Actions[0].Target);
        Assert.Equal("{badArg}", resolved.Actions[0].Arguments);
        Assert.Equal("Wait {badSnooze}", resolved.Snoozes[0].Label);
        Assert.Contains("missing", resolved.UnknownPlaceholders);
        Assert.Contains("badLabel", resolved.UnknownPlaceholders);
        Assert.Contains("badTarget", resolved.UnknownPlaceholders);
        Assert.Contains("badArg", resolved.UnknownPlaceholders);
        Assert.Contains("badSnooze", resolved.UnknownPlaceholders);
        Assert.DoesNotContain("title", resolved.UnknownPlaceholders);
    }

    [Fact]
    public void ResolveForDisplay_HidesSnoozeButtonsAtMaxCountAndUsesSampleRandom()
    {
        var store = new ReminderStore
        {
            SnoozeMinutes = 5,
            SnoozeMinutesSecondary = 60,
        };
        var reminder = new Reminder
        {
            Message = "{random:Hello|Bye}",
            Snooze = new SnoozeSettings
            {
                UseGlobal = false,
                ButtonCount = 2,
                DurationSeconds = 10,
                Duration2Seconds = 20,
                MaxCount = 1,
            },
            SnoozeCount = 1,
        };

        var blocked = PopupConfigResolver.ResolveForDisplay(new PopupConfig(), reminder, store, sample: true);
        Assert.Empty(blocked.Snoozes);
        Assert.Equal(1, blocked.MaxSnoozeCount);
        Assert.Equal("Hello", blocked.Config.Message);

        reminder.SnoozeCount = 0;
        var allowed = PopupConfigResolver.ResolveForDisplay(new PopupConfig(), reminder, store, sample: true);
        Assert.Equal(2, allowed.Snoozes.Count);
        Assert.Equal("Hello", allowed.Config.Message);

        var context = new PlaceholderContext { Sample = false, Random = new Random(7) };
        var random = PopupConfigResolver.ResolveForDisplay(new PopupConfig(), reminder, store, context);
        Assert.Contains(random.Config.Message, new[] { "Hello", "Bye" });

        // Global varsayılanlara dönüş: UseGlobal true iken kişisel ayarlar yok sayılır.
        reminder.Snooze.UseGlobal = true;
        reminder.SnoozeCount = 5;
        var globalPlan = PopupConfigResolver.ResolveForDisplay(new PopupConfig(), reminder, store);
        Assert.Equal(2, globalPlan.Snoozes.Count);
        Assert.Equal(300, globalPlan.Snoozes[0].Seconds);
        Assert.Equal(3600, globalPlan.Snoozes[1].Seconds);
        Assert.True(globalPlan.UseGlobalSnooze);
        Assert.Equal(0, globalPlan.MaxSnoozeCount);
    }
}
