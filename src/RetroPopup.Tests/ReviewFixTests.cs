using System.Globalization;
using RetroPopup.Models;
using RetroPopup.Services;
using Xunit;

namespace RetroPopup.Tests;

public class ReviewFixTests
{
    [Theory]
    [InlineData("{date:Q}")]
    [InlineData("{time:%}")]
    [InlineData("{datetime:zzzzzzzzzzzzzzzzzzzz}")]
    public void Placeholder_InvalidDateFormat_DoesNotThrow(string template)
    {
        var ctx = new PlaceholderContext { Now = new DateTime(2026, 5, 4, 10, 30, 0), Culture = CultureInfo.InvariantCulture };
        string result = PlaceholderEngine.Resolve(template, ctx);
        Assert.False(string.IsNullOrEmpty(result));
    }

    [Fact]
    public void NormalizeConfig_ClampsOutOfRangeAndNonFiniteValues()
    {
        var config = new PopupConfig
        {
            Width = 100000, Height = -5, Radius = 999, DisplaySeconds = -1, AnimationSpeed = 0,
            Opacity = float.NaN, FontSizeTitle = 0, FontSizeName = -3, FontSizeMessage = float.PositiveInfinity, FontSizeButton = 500,
        };
        ThemeCatalog.NormalizeConfig(config);
        Assert.Equal(1920, config.Width);
        Assert.Equal(180, config.Height);
        Assert.Equal(60, config.Radius);
        Assert.Equal(0, config.DisplaySeconds);
        Assert.Equal(1, config.AnimationSpeed);
        Assert.Equal(1.0f, config.Opacity);
        Assert.Equal(8f, config.FontSizeTitle);
        Assert.Equal(8f, config.FontSizeName);
        Assert.Equal(17f, config.FontSizeMessage);
        Assert.Equal(48f, config.FontSizeButton);
    }

    [Fact]
    public void Resolver_ClampsHandEditedOverrides()
    {
        var reminder = new Reminder { AppearanceOverride = new AppearanceOverride { Width = 0, FontSizeTitle = -1 } };
        var resolved = PopupConfigResolver.Resolve(new PopupConfig(), reminder, null);
        Assert.Equal(320, resolved.Width);
        Assert.Equal(8f, resolved.FontSizeTitle);
    }

    [Fact]
    public void TagService_IsNameTaken_IgnoresCaseSpacesAndSelf()
    {
        var a = new Tag { Id = Guid.NewGuid(), Name = "İş" };
        var b = new Tag { Id = Guid.NewGuid(), Name = "Ev" };
        var tags = new[] { a, b };
        Assert.True(TagService.IsNameTaken(tags, "  ev ", Guid.NewGuid()));
        Assert.False(TagService.IsNameTaken(tags, "Ev", b.Id));
        Assert.False(TagService.IsNameTaken(tags, "Yeni", Guid.NewGuid()));
        Assert.False(TagService.IsNameTaken(tags, "  ", Guid.NewGuid()));
    }

    [Fact]
    public void Interval_WithActiveHours_SkipsToWindowEdgesForSecondIntervals()
    {
        var r = new Reminder
        {
            Kind = ScheduleKind.Interval,
            IntervalSeconds = 1,
            Anchor = new DateTime(2026, 5, 4, 0, 0, 0),
            UseActiveHours = true,
            ActiveFrom = "09:00",
            ActiveTo = "17:00",
            LastTriggeredAt = new DateTime(2026, 5, 4, 16, 59, 59),
        };
        var night = new DateTime(2026, 5, 4, 20, 0, 30);
        Assert.Equal(new DateTime(2026, 5, 5, 9, 0, 0), ReminderSchedule.GetNextTrigger(r, night));

        var morning = new DateTime(2026, 5, 5, 3, 0, 0);
        Assert.Equal(new DateTime(2026, 5, 5, 9, 0, 0), ReminderSchedule.GetNextTrigger(r, morning));

        // Pencere içindeyken sıradaki saniye.
        var inside = new DateTime(2026, 5, 5, 10, 0, 0);
        r.LastTriggeredAt = inside;
        Assert.Equal(inside.AddSeconds(1), ReminderSchedule.GetNextTrigger(r, inside));
    }

    [Fact]
    public void Export_ShareMode_StripsPersonalRuntimeState()
    {
        var store = new ReminderStore { Paused = true };
        store.Reminders.Add(new Reminder
        {
            Title = "x", Kind = ScheduleKind.Daily,
            SnoozeUntil = DateTime.Now.AddHours(1), SnoozeCount = 3, TriggerCount = 9,
            LastTriggeredAt = new DateTime(2026, 1, 1, 8, 0, 0),
        });
        var share = TransferService.BuildExport(store, new PopupConfig(),
            new ExportRequest { IncludeGlobalSettings = true, ShareMode = true });
        var r = Assert.Single(share.Envelope.Reminders);
        Assert.Null(r.SnoozeUntil);
        Assert.Equal(0, r.SnoozeCount);
        Assert.Equal(0, r.TriggerCount);
        Assert.NotNull(r.LastTriggeredAt);
        Assert.False(share.Envelope.GlobalSettings!.Paused);

        var backup = TransferService.BuildExport(store, new PopupConfig(),
            new ExportRequest { IncludeGlobalSettings = true });
        Assert.True(backup.Envelope.GlobalSettings!.Paused);
        Assert.Equal(9, backup.Envelope.Reminders[0].TriggerCount);
    }

    [Fact]
    public void Export_ShareMode_StripsFilePaths_AndImportKeepsReceiversOwn()
    {
        var store = new ReminderStore();
        var preset = new ThemePreset
        {
            Id = Guid.NewGuid(), Name = "p",
            Config = new PopupConfig { SoundPath = @"C:\Users\sender\p.wav", AvatarImagePath = @"C:\Users\sender\p.png" },
        };
        store.Presets.Add(preset);
        store.Reminders.Add(new Reminder
        {
            Id = Guid.NewGuid(), Title = "x", Kind = ScheduleKind.Daily, PresetId = preset.Id,
            AppearanceOverride = new AppearanceOverride { SoundPath = @"C:\Users\sender\r.wav", AvatarImagePath = "default" },
        });
        var config = new PopupConfig { SoundPath = @"C:\Users\sender\g.wav", AvatarImagePath = @"C:\Users\sender\g.png" };

        var share = TransferService.BuildExport(store, config,
            new ExportRequest { IncludeReminders = true, IncludePresets = true, IncludeGlobalSettings = true, ShareMode = true });
        string json = TransferService.Serialize(share.Envelope);
        Assert.DoesNotContain("sender", json);
        // Gönderenin kendi ayarları değişmez.
        Assert.Equal(@"C:\Users\sender\g.wav", config.SoundPath);
        Assert.Equal(@"C:\Users\sender\p.wav", preset.Config.SoundPath);

        var target = new ReminderStore();
        var targetConfig = new PopupConfig { SoundPath = @"D:\mine.wav", AvatarImagePath = @"D:\mine.png" };
        Assert.True(TransferService.ImportJson(target, targetConfig, json).Success);

        Assert.Equal(@"D:\mine.wav", targetConfig.SoundPath);
        Assert.Equal(@"D:\mine.png", targetConfig.AvatarImagePath);
        Assert.Equal(@"D:\mine.wav", Assert.Single(target.Presets).Config.SoundPath);
        var imported = Assert.Single(target.Reminders).AppearanceOverride!;
        Assert.Null(imported.SoundPath);
        Assert.Equal("default", imported.AvatarImagePath);
    }

    [Fact]
    public void AllThemes_HaveUniqueIdsAndDistinctPalettes()
    {
        var themes = ThemeCatalog.Themes;
        Assert.Equal(themes.Count, themes.Select(t => t.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(themes.Count, themes.Select(t => (t.ColorPrimary, t.ColorSecondary, t.ColorAccent)).Distinct().Count());
        foreach (var t in themes)
            Assert.NotEqual(t.DisplayNameKey, RetroPopup.Properties.Strings.Get(t.DisplayNameKey));
    }

    [Theory]
    [InlineData(448, 216, 1f)]
    [InlineData(320, 180, 1f)]
    [InlineData(900, 500, 2f)]
    public void AllThemes_RenderWithoutThrowing(int w, int h, float scale)
    {
        foreach (var t in ThemeCatalog.Themes)
        {
            var cfg = new PopupConfig { Theme = t.Id, Message = new string('x', 400) };
            ThemeCatalog.ApplyDefaults(cfg);
            var r = new RetroPopup.Rendering.PopupRenderer(cfg, null, new System.Drawing.Size(w, h), scale);
            r.SetItems(
                new[] { new PopupActionItem { Label = "Tamam" }, new PopupActionItem { Label = "Aç" }, new PopupActionItem { Label = "Kapat" } },
                new[] { new PopupSnoozeItem { Seconds = 300, Label = "5 dk" } });
            r.HoverClose = true;
            using var bmp = new System.Drawing.Bitmap(w, h);
            using var g = System.Drawing.Graphics.FromImage(bmp);
            r.Draw(g);
        }
    }
}
