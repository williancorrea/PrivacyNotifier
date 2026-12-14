using CamMicIndicator.Core.Domain;

namespace CamMicIndicator.Core.Tests.Domain;

public class AppIdsTests
{
    [Fact]
    public void Given_MixedCasePath_When_FromExecutablePath_Then_ReturnsLowerCase()
    {
        Assert.Equal("c:\\program files\\app\\app.exe", AppIds.FromExecutablePath("C:\\Program Files\\App\\App.EXE"));
    }

    [Fact]
    public void Given_RelativeSegments_When_FromExecutablePath_Then_NormalizesPath()
    {
        Assert.Equal("c:\\apps\\app.exe", AppIds.FromExecutablePath("C:\\Apps\\Sub\\..\\.\\App.exe"));
    }

    [Fact]
    public void Given_ForwardSlashes_When_FromExecutablePath_Then_UsesBackslashes()
    {
        Assert.Equal("c:\\apps\\app.exe", AppIds.FromExecutablePath("C:/Apps/App.exe"));
    }

    [Fact]
    public void Given_SameAppWrittenDifferently_When_FromExecutablePath_Then_ReturnsSameId()
    {
        var first = AppIds.FromExecutablePath("C:\\Apps\\App.exe");
        var second = AppIds.FromExecutablePath("c:/apps/x/../APP.EXE");

        Assert.Equal(first, second);
        Assert.Equal(first, AppIds.FromExecutablePath("C:\\Apps\\App.exe"));
    }

    [Fact]
    public void Given_RelativePath_When_FromExecutablePath_Then_ReturnsRootedPath()
    {
        Assert.True(Path.IsPathRooted(AppIds.FromExecutablePath("app.exe")));
    }

    [Fact]
    public void Given_NullPath_When_FromExecutablePath_Then_ThrowsArgumentException()
    {
        Assert.ThrowsAny<ArgumentException>(() => AppIds.FromExecutablePath(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_EmptyOrWhitespacePath_When_FromExecutablePath_Then_ThrowsArgumentException(string path)
    {
        Assert.Throws<ArgumentException>(() => AppIds.FromExecutablePath(path));
    }

    [Fact]
    public void Given_ProcessId_When_ForProtectedProcess_Then_ReturnsPidPrefixedId()
    {
        Assert.Equal("pid:1234", AppIds.ForProtectedProcess(1234));
    }
}
