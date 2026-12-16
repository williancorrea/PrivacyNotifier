using CamMicIndicator.Core.Notifications;

namespace CamMicIndicator.Core.Tests.Notifications;

public sealed class ToastIconLocationTests
{
    private const string LocalFolder = @"C:\Users\Test\AppData\Local\Packages\Pkg\LocalState";

    [Fact]
    public void Given_NullFolder_When_ForUnpackaged_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => ToastIconLocation.ForUnpackaged(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankFolder_When_ForUnpackaged_Then_ThrowsArgument(string folder)
    {
        Assert.Throws<ArgumentException>(() => ToastIconLocation.ForUnpackaged(folder));
    }

    [Fact]
    public void Given_NullFolder_When_ForPackaged_Then_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => ToastIconLocation.ForPackaged(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankFolder_When_ForPackaged_Then_ThrowsArgument(string folder)
    {
        Assert.Throws<ArgumentException>(() => ToastIconLocation.ForPackaged(folder));
    }

    [Fact]
    public void Given_Folder_When_ForUnpackaged_Then_FolderIsTheGivenOne()
    {
        Assert.Equal(@"C:\icons", ToastIconLocation.ForUnpackaged(@"C:\icons").Folder);
    }

    [Fact]
    public void Given_LocalFolder_When_ForPackaged_Then_FolderIsToastIconsUnderIt()
    {
        var location = ToastIconLocation.ForPackaged(LocalFolder);

        Assert.Equal(Path.Combine(LocalFolder, "toast-icons"), location.Folder);
    }

    [Theory]
    [InlineData(null)]
    public void Given_NullPath_When_ToUri_Then_ThrowsArgumentNull(string? path)
    {
        var location = ToastIconLocation.ForUnpackaged(@"C:\icons");

        Assert.Throws<ArgumentNullException>(() => location.ToUri(path!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Given_BlankPath_When_ToUri_Then_ThrowsArgument(string path)
    {
        Assert.Throws<ArgumentException>(() => ToastIconLocation.ForUnpackaged(@"C:\icons").ToUri(path));
        Assert.Throws<ArgumentException>(() => ToastIconLocation.ForPackaged(LocalFolder).ToUri(path));
    }

    [Fact]
    public void Given_Unpackaged_When_ToUri_Then_ReturnsFileUri()
    {
        var path = @"C:\icons\teams.png";

        var uri = ToastIconLocation.ForUnpackaged(@"C:\icons").ToUri(path);

        Assert.Equal(new Uri(path), uri);
        Assert.True(uri.IsFile);
    }

    [Fact]
    public void Given_Packaged_When_ToUri_Then_ReturnsMsAppDataUriWithFileNameOnly()
    {
        var location = ToastIconLocation.ForPackaged(LocalFolder);

        var uri = location.ToUri(Path.Combine(location.Folder, "teams.png"));

        Assert.Equal("ms-appdata:///local/toast-icons/teams.png", uri.AbsoluteUri);
    }

    [Fact]
    public void Given_PackagedFileNameWithSpaceAndHash_When_ToUri_Then_EscapesTheName()
    {
        var location = ToastIconLocation.ForPackaged(LocalFolder);

        var uri = location.ToUri(Path.Combine(location.Folder, "my icon#1.png"));

        Assert.Equal("ms-appdata:///local/toast-icons/my%20icon%231.png", uri.AbsoluteUri);
    }
}
