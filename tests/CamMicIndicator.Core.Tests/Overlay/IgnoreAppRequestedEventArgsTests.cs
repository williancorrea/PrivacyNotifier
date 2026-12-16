using CamMicIndicator.Core.Overlay;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class IgnoreAppRequestedEventArgsTests
{
    [Fact]
    public void Given_Values_When_Constructed_Then_ExposesThem()
    {
        var args = new IgnoreAppRequestedEventArgs("c:\\teams.exe", "Teams");

        Assert.Equal("c:\\teams.exe", args.AppId);
        Assert.Equal("Teams", args.DisplayName);
    }

    [Fact]
    public void Given_NullAppId_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new IgnoreAppRequestedEventArgs(null!, "Teams"));
    }

    [Fact]
    public void Given_NullDisplayName_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new IgnoreAppRequestedEventArgs("c:\\teams.exe", null!));
    }
}
