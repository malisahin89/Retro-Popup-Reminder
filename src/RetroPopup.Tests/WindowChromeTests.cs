using System.Drawing;
using RetroPopup.Models;
using RetroPopup.Rendering;
using Xunit;

namespace RetroPopup.Tests;

public class WindowChromeTests
{
    private static readonly Size Window = new(448, 216);

    private static PopupRenderer Renderer(string theme)
    {
        var config = new PopupConfig { Theme = theme, Title = "1 new message for you", ButtonText = "OK" };
        ThemeCatalog.ApplyDefaults(config);
        return new PopupRenderer(config, null, Window, 1f);
    }

    [Theory]
    [InlineData("macOS Aqua")]
    [InlineData("Classic Mac")]
    [InlineData("Amiga")]
    public void CloseButton_IsOnTheLeftAndClearOfCenteredTitle(string theme)
    {
        var renderer = Renderer(theme);
        var card = Rectangle.FromLTRB(15, 15, Window.Width - 15, Window.Height - 15);
        var title = renderer.TitleRect(card);

        Assert.True(card.Contains(renderer.CloseRect));
        Assert.True(renderer.CloseRect.Right <= title.Left);
        Assert.Equal(card.Left + card.Width / 2f, title.Left + title.Width / 2f, 1f);
    }

    [Fact]
    public void OtherThemes_KeepCloseButtonOnTheRight() =>
        Assert.True(Renderer(ThemeCatalog.ClassicMsn).CloseRect.Left > Window.Width / 2);

    [Fact]
    public void ClassicMac_ButtonsHaveAVisibleOutline()
    {
        var renderer = Renderer("Classic Mac");
        using var bitmap = new Bitmap(Window.Width, Window.Height);
        using (var g = Graphics.FromImage(bitmap)) renderer.Draw(g);

        Rectangle button = renderer.ActionHits[0].Rect;
        int y = button.Y + button.Height / 2;
        float darkest = Enumerable.Range(button.X - 1, 4).Min(x => bitmap.GetPixel(x, y).GetBrightness());

        Assert.True(darkest < 0.5f);
    }
}
