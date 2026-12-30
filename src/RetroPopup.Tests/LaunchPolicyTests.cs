using RetroPopup.Services;

namespace RetroPopup.Tests;

public class LaunchPolicyTests
{
    [Theory]
    [InlineData("https://example.com/a?b=c", false)]
    [InlineData("HTTP://example.com", false)]
    [InlineData("  https://example.com  ", false)]
    [InlineData("mailto:a@example.com", false)]
    [InlineData("file:///C:/Windows/System32/calc.exe", true)]
    [InlineData(@"C:\Windows\System32\calc.exe", true)]
    [InlineData(@"\\host\share\a.txt", true)]
    [InlineData("ms-settings:privacy", true)]
    [InlineData("javascript:alert(1)", true)]
    [InlineData("calc.exe", true)]
    [InlineData("www.example.com", true)]
    [InlineData("https://example.com/\" --flag", true)]
    [InlineData("", true)]
    [InlineData(null, true)]
    public void Url_OnlyWebAndMailOpenWithoutConfirmation(string? target, bool needsConfirmation) =>
        Assert.Equal(needsConfirmation, LaunchPolicy.UrlNeedsConfirmation(target));

    [Theory]
    [InlineData(@"C:\docs\a.pdf", false)]
    [InlineData(@"C:\docs\a.TXT", false)]
    [InlineData(@"C:\docs\a.png", false)]
    [InlineData(@"C:\docs\a.exe", true)]
    [InlineData(@"C:\docs\a.lnk", true)]
    [InlineData(@"C:\docs\a.hta", true)]
    [InlineData(@"C:\docs\a.html", true)]
    [InlineData(@"C:\docs\a.docm", true)]
    [InlineData(@"C:\docs\a.pdf.exe", true)]
    [InlineData(@"C:\docs\a.exe.", true)]
    [InlineData(@"C:\docs\a.hta:b.txt", true)]
    [InlineData(@"C:\docs\noextension", true)]
    [InlineData(@"\\host\share\a.pdf", true)]
    public void File_OnlyAllowListedExtensionsOpenWithoutConfirmation(string target, bool needsConfirmation) =>
        Assert.Equal(needsConfirmation, LaunchPolicy.FileNeedsConfirmation(target));

    [Theory]
    [InlineData(@"\\host\share", true)]
    [InlineData("//host/share", true)]
    [InlineData(@"\/host\share", true)]
    [InlineData(@"\\?\UNC\host\share", true)]
    [InlineData(@"\??\UNC\host\share", true)]
    [InlineData(@"  \\host\share", true)]
    [InlineData(@"C:\a", false)]
    [InlineData(@"\a", false)]
    [InlineData("a.txt", false)]
    public void NetworkPath_IsDetectedFromTextAlone(string target, bool network) =>
        Assert.Equal(network, LaunchPolicy.IsNetworkPath(target));

    [Fact]
    public void LocalFileExists_RefusesDevicePathEvenWhenTheFileExists()
    {
        string file = Path.GetTempFileName();
        try
        {
            // \\?\ öneki aynı dosyayı gösterir; File.Exists bulur, politika reddeder.
            Assert.True(File.Exists(@"\\?\" + file));
            Assert.True(LaunchPolicy.LocalFileExists(file));
            Assert.False(LaunchPolicy.LocalFileExists(@"\\?\" + file));
            Assert.Null(RetroPopup.Rendering.PopupRenderer.LoadImage(@"\\?\" + file));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData("a\r\n\r\n\r\nb", "a b")]
    [InlineData("a          b  ", "a b")]
    [InlineData("foto\u202Egpj.exe", "foto gpj.exe")]
    public void ForDisplay_RemovesCharactersThatCanHideTheTarget(string text, string shown) =>
        Assert.Equal(shown, LaunchPolicy.ForDisplay(text));

    [Fact]
    public void ForDisplay_ShortensFromTheMiddle() =>
        Assert.Equal("aaaaa … .exe!", LaunchPolicy.ForDisplay(new string('a', 50) + ".exe!", 10));
}
