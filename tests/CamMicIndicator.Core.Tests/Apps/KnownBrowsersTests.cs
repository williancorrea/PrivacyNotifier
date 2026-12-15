using CamMicIndicator.Core.Apps;

namespace CamMicIndicator.Core.Tests.Apps;

public class KnownBrowsersTests
{
    [Theory]
    [InlineData("chrome.exe")]
    [InlineData("msedge.exe")]
    [InlineData("firefox.exe")]
    [InlineData("brave.exe")]
    [InlineData("opera.exe")]
    public void Given_BrowserExecutableName_When_IsBrowser_Then_ReturnsTrue(string name)
    {
        Assert.True(KnownBrowsers.IsBrowser(name));
    }

    [Theory]
    [InlineData("CHROME.EXE")]
    [InlineData("MsEdge.exe")]
    [InlineData("c:\\program files\\google\\chrome\\application\\chrome.exe")]
    [InlineData("C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\MSEDGE.EXE")]
    public void Given_BrowserPathOrOtherCasing_When_IsBrowser_Then_ReturnsTrue(string path)
    {
        Assert.True(KnownBrowsers.IsBrowser(path));
    }

    [Theory]
    [InlineData("msedgewebview2.exe")]
    [InlineData("c:\\program files\\microsoft\\teams\\teams.exe")]
    [InlineData("chrome")]
    [InlineData("notchrome.exe")]
    [InlineData("pid:123")]
    [InlineData("")]
    public void Given_NonBrowser_When_IsBrowser_Then_ReturnsFalse(string path)
    {
        Assert.False(KnownBrowsers.IsBrowser(path));
    }

    [Fact]
    public void Given_NullPath_When_IsBrowser_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => KnownBrowsers.IsBrowser(null!));
    }
}
