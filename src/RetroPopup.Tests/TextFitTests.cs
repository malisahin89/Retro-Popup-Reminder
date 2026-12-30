using System.Drawing;
using RetroPopup.Models;
using RetroPopup.Rendering;
using Xunit;

namespace RetroPopup.Tests;

public class TextFitTests
{
    private const string LongLabel = "Open the quarterly maintenance report folder now";

    private static PopupRenderer Renderer(string theme) =>
        new(new PopupConfig { Theme = theme, FontSizeButton = 16f }, null, new Size(448, 216), 1f);

    private static List<PopupActionItem> Actions(params string[] labels) =>
        labels.Select(l => new PopupActionItem { Kind = ReminderActionKind.Close, Label = l, Icon = "link" }).ToList();

    private static List<PopupSnoozeItem> Snoozes(params string[] labels) =>
        labels.Select(l => new PopupSnoozeItem { Seconds = 300, Label = l }).ToList();

    public static IEnumerable<object[]> AllThemes() => ThemeCatalog.Themes.Select(t => new object[] { t.Id });

    [Theory]
    [MemberData(nameof(AllThemes))]
    public void ShortLabels_StayVisibleInEveryTheme(string theme)
    {
        var renderer = Renderer(theme);
        renderer.SetItems(Actions("Open", "Done"), Snoozes("5 min"));

        Assert.Null(renderer.OverflowHit);
        Assert.Equal(2, renderer.ActionHits.Count);
        Assert.Single(renderer.SnoozeHits);
    }

    [Theory]
    [MemberData(nameof(AllThemes))]
    public void EveryTheme_DrawsAtSmallAndLargeSizes(string theme)
    {
        var config = new PopupConfig { Theme = theme, Title = LongLabel, Name = LongLabel, Message = LongLabel };
        ThemeCatalog.ApplyDefaults(config);
        foreach (var (size, scale) in new[] { (new Size(320, 180), 1f), (new Size(896, 432), 2f) })
        {
            var renderer = new PopupRenderer(config, null, size, scale);
            using var bitmap = new Bitmap(size.Width, size.Height);
            using var g = Graphics.FromImage(bitmap);
            renderer.Draw(g);
        }
    }

    [Fact]
    public void CrowdedRow_ShrinksButtonFont()
    {
        var renderer = Renderer(ThemeCatalog.ClassicMsn);
        renderer.SetItems(Actions("Open website", "Run backup"), Snoozes("10 minutes"));

        Assert.True(renderer.ButtonFontSize < 16f);
        Assert.True(renderer.ButtonFontSize >= 9f);
    }

    [Fact]
    public void LabelsThatStillDoNotFit_MoveToOverflow()
    {
        var renderer = Renderer(ThemeCatalog.ClassicMsn);
        renderer.SetItems(Actions("Open", LongLabel, LongLabel), null);

        Assert.Single(renderer.ActionHits);
        Assert.Equal(new[] { 1, 2 }, renderer.OverflowHit!.HiddenActionIndices);
    }

    [Fact]
    public void SingleLongLabel_IsShownNotHidden()
    {
        var renderer = Renderer(ThemeCatalog.ClassicMsn);
        renderer.SetItems(Actions(LongLabel), null);

        Assert.Single(renderer.ActionHits);
        Assert.Null(renderer.OverflowHit);
    }

    [Fact]
    public void LongSnoozeLabels_AreNarrowedNotDropped()
    {
        var renderer = Renderer(ThemeCatalog.ClassicMsn);
        renderer.SetItems(Actions("Open"), Snoozes(LongLabel, LongLabel));

        Assert.Single(renderer.ActionHits);
        Assert.Equal(2, renderer.SnoozeHits.Count);
    }

    [Fact]
    public void FitLineSize_ShrinksOnlyWhenNeededAndStopsAtFloor()
    {
        var renderer = Renderer(ThemeCatalog.ClassicMsn);
        using var surface = new Bitmap(1, 1);
        using var g = Graphics.FromImage(surface);

        Assert.Equal(16f, renderer.FitLineSize(g, "Hi", "Segoe UI", 16f, 300));
        Assert.InRange(renderer.FitLineSize(g, "1 new message for you", "Consolas", 16f, 200), 9f, 15.5f);
        Assert.Equal(9f, renderer.FitLineSize(g, LongLabel, "Segoe UI", 16f, 40));
    }
}
