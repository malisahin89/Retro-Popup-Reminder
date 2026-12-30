using System.Drawing;
using System.Reflection;
using RetroPopup.Models;
using RetroPopup.Rendering;

namespace RetroPopup.Tests;

public class ThemeContrastTests
{
    private static PopupConfig Defaults(string theme)
    {
        var config = new PopupConfig { Theme = theme };
        ThemeCatalog.ApplyDefaults(config);
        return config;
    }

    private static object Palette(PopupConfig config, string method = "GetPalette")
    {
        var renderer = new PopupRenderer(config, null, new Size(448, 216), 1f);
        return typeof(PopupRenderer).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(renderer, null)!;
    }

    private static Color Part(PopupConfig config, string part)
    {
        object palette = Palette(config);
        return (Color)palette.GetType().GetProperty(part)!.GetValue(palette)!;
    }

    [Fact]
    public void DefaultPalettes_AreNeverCorrected()
    {
        foreach (var theme in ThemeCatalog.Themes)
            Assert.Equal(Palette(Defaults(theme.Id), "GetRawPalette"), Palette(Defaults(theme.Id)));
    }

    [Theory]
    [InlineData(ThemeCatalog.Dark)]
    [InlineData(ThemeCatalog.Terminal)]
    [InlineData(ThemeCatalog.Neon)]
    [InlineData(ThemeCatalog.Minecraft)]
    [InlineData(ThemeCatalog.Cs2)]
    [InlineData(ThemeCatalog.Pubg)]
    [InlineData(ThemeCatalog.Dota2)]
    [InlineData(ThemeCatalog.Metin2)]
    [InlineData(ThemeCatalog.Fortnite)]
    public void CustomWhiteBackground_KeepsBlackTextAndFixesWhiteText(string theme)
    {
        var config = Defaults(theme);
        config.ColorSecondary = "#FFFFFF";
        config.ColorText = config.ColorMessage = "#000000";
        Assert.Equal(Color.Black.ToArgb(), Part(config, "Name").ToArgb());
        Assert.Equal(Color.Black.ToArgb(), Part(config, "Message").ToArgb());

        config.ColorText = config.ColorMessage = "#FFFFFF";
        Assert.NotEqual(Color.White.ToArgb(), Part(config, "Name").ToArgb());
        Assert.NotEqual(Color.White.ToArgb(), Part(config, "Message").ToArgb());
    }

    [Fact]
    public void Windows11_BodyStaysOnWhitePanelButTitleFollowsOuterSurface()
    {
        var config = Defaults(ThemeCatalog.Windows11);
        config.ColorSecondary = "#101010";
        Assert.Equal(Color.FromArgb(0x1A, 0x1A, 0x1A).ToArgb(), Part(config, "Name").ToArgb());
        Assert.Equal(Color.White.ToArgb(), Part(config, "Title").ToArgb());
    }

    [Theory]
    [InlineData(ThemeCatalog.Windows95)]
    [InlineData(ThemeCatalog.Pixel)]
    public void TitleBar_FollowsPrimary(string theme)
    {
        var config = Defaults(theme);
        config.ColorPrimary = "#FFFFFF";
        Assert.NotEqual(Color.White.ToArgb(), Part(config, "Title").ToArgb());
    }

    [Fact]
    public void Sunset_UsesMixOfPrimaryAndSecondary()
    {
        var config = Defaults(ThemeCatalog.Sunset);
        config.ColorPrimary = config.ColorSecondary = "#FFFFFF";
        Assert.NotEqual(Color.White.ToArgb(), Part(config, "Name").ToArgb());
    }
}
