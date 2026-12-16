using CamMicIndicator.Core.IgnoredApps;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Tests.IgnoredApps;

public sealed class IgnoredAppListTests
{
    [Fact]
    public void Given_Comparer_When_ComparingDifferentCase_Then_IsEqual()
    {
        Assert.True(IgnoredAppList.AppIdComparer.Equals("C:\\Apps\\Teams.exe", "c:\\apps\\teams.exe"));
    }

    [Fact]
    public void Given_NullList_When_Contains_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => IgnoredAppList.Contains(null!, "id"));
    }

    [Fact]
    public void Given_NullAppId_When_Contains_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => IgnoredAppList.Contains([], null!));
    }

    [Theory]
    [InlineData("c:\\apps\\teams.exe", true)]
    [InlineData("C:\\APPS\\TEAMS.EXE", true)]
    [InlineData("c:\\apps\\zoom.exe", false)]
    public void Given_List_When_Contains_Then_ComparesIgnoringCase(string appId, bool expected)
    {
        IgnoredApp[] apps = [new("c:\\apps\\teams.exe", "Teams")];

        Assert.Equal(expected, IgnoredAppList.Contains(apps, appId));
    }

    [Fact]
    public void Given_EmptyList_When_Contains_Then_ReturnsFalse()
    {
        Assert.False(IgnoredAppList.Contains([], "c:\\apps\\teams.exe"));
    }

    [Fact]
    public void Given_NullAppId_When_CanIgnore_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => IgnoredAppList.CanIgnore(null!));
    }

    [Theory]
    [InlineData("c:\\apps\\teams.exe", true)]
    [InlineData("pid:1234", false)]
    [InlineData("pid:abc", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void Given_AppId_When_CanIgnore_Then_RejectsBlankAndProtectedIds(string appId, bool expected)
    {
        Assert.Equal(expected, IgnoredAppList.CanIgnore(appId));
    }

    [Fact]
    public void Given_NullAppId_When_IsBrowser_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => IgnoredAppList.IsBrowser(null!));
    }

    [Theory]
    [InlineData("c:\\program files\\google\\chrome\\application\\chrome.exe", true)]
    [InlineData("c:\\apps\\teams.exe", false)]
    [InlineData("", false)]
    [InlineData("pid:12", false)]
    public void Given_AppId_When_IsBrowser_Then_RequiresIgnorableKnownBrowser(string appId, bool expected)
    {
        Assert.Equal(expected, IgnoredAppList.IsBrowser(appId));
    }
}
