using CamMicIndicator.Core.Notifications;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Notifications;

public sealed class ToastIconFilesTests : IDisposable
{
    private const string AppId = "c:\\apps\\teams.exe";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "CamMicIndicatorTests-" + Guid.NewGuid().ToString("N"));
    private readonly RecordingDebugLog _log = new();
    private readonly List<IDisposable> _holders = [];

    public void Dispose()
    {
        foreach (var holder in _holders)
        {
            holder.Dispose();
        }

        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private string Folder => Path.Combine(_root, "toast-icons");

    private ToastIconFiles Create() => new(Folder, _log);

    private static string PathOf(string folder, string appId) => Path.Combine(folder, NotificationService.TagFor(appId) + ".png");

    private static bool WriteBytes(Stream stream)
    {
        stream.WriteByte(7);
        return true;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Given_BlankFolder_When_Constructing_Then_ThrowsArgumentException(string? folder)
    {
        Assert.Throws<ArgumentException>(() => new ToastIconFiles(folder!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Constructing_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ToastIconFiles(Folder, null!));
    }

    [Fact]
    public void Given_Folder_When_ReadingFolder_Then_ReturnsIt()
    {
        Assert.Equal(Folder, Create().Folder);
    }

    [Fact]
    public void Given_NullAppId_When_GetOrCreate_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().GetOrCreate(null!, WriteBytes));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Given_BlankAppId_When_GetOrCreate_Then_ThrowsArgumentException(string appId)
    {
        Assert.Throws<ArgumentException>(() => Create().GetOrCreate(appId, WriteBytes));
    }

    [Fact]
    public void Given_NullWriter_When_GetOrCreate_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().GetOrCreate(AppId, null!));
    }

    [Fact]
    public void Given_FirstCall_When_GetOrCreate_Then_WritesFileNamedByTagAndCreatesFolder()
    {
        var files = Create();

        var path = files.GetOrCreate(AppId, WriteBytes);

        Assert.Equal(PathOf(Folder, AppId), path);
        Assert.Equal([7], File.ReadAllBytes(path!));
    }

    [Fact]
    public void Given_FileAlreadyWritten_When_GetOrCreateAgain_Then_ReturnsCachedPathWithoutWriting()
    {
        var files = Create();
        var writes = 0;
        var first = files.GetOrCreate(AppId, s => { writes++; return WriteBytes(s); });

        var second = files.GetOrCreate(AppId, s => { writes++; return WriteBytes(s); });

        Assert.Equal(first, second);
        Assert.Equal(1, writes);
    }

    [Fact]
    public void Given_WriterReturnsFalse_When_GetOrCreate_Then_ReturnsNullDeletesFileAndRetriesNextTime()
    {
        var files = Create();
        var writes = 0;

        var first = files.GetOrCreate(AppId, _ => { writes++; return false; });
        var second = files.GetOrCreate(AppId, _ => { writes++; return false; });

        Assert.Null(first);
        Assert.Null(second);
        Assert.Equal(2, writes);
        Assert.False(File.Exists(PathOf(Folder, AppId)));
    }

    [Fact]
    public void Given_WriterThrows_When_GetOrCreate_Then_LogsDeletesPartialFileAndRetriesNextTime()
    {
        var files = Create();

        var first = files.GetOrCreate(AppId, s => { s.WriteByte(1); throw new IOException("Simulated write failure."); });
        var second = files.GetOrCreate(AppId, WriteBytes);

        Assert.Null(first);
        Assert.Contains(_log.Messages, m => m.Contains("Could not write the toast icon", StringComparison.Ordinal));
        Assert.Contains(_log.Exceptions, e => e.Message == "Simulated write failure.");
        Assert.Equal(PathOf(Folder, AppId), second);
    }

    [Fact]
    public void Given_PartialFileCannotBeDeleted_When_WriterThrows_Then_LogsBothFailures()
    {
        var files = Create();
        var path = PathOf(Folder, AppId);

        var result = files.GetOrCreate(AppId, _ =>
        {
            // A second handle that does not share deletion keeps the file from being deleted.
            _holders.Add(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            throw new IOException("Simulated write failure.");
        });

        Assert.Null(result);
        Assert.Contains(_log.Messages, m => m.Contains("Could not write the toast icon", StringComparison.Ordinal));
        Assert.Contains(_log.Messages, m => m.Contains("Could not delete the partial toast icon", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_FileCannotBeDeleted_When_WriterReturnsFalse_Then_ReturnsNullAndLogs()
    {
        var files = Create();
        var path = PathOf(Folder, AppId);

        var result = files.GetOrCreate(AppId, _ =>
        {
            _holders.Add(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
            return false;
        });

        Assert.Null(result);
        Assert.Contains(_log.Messages, m => m.Contains("Could not write the toast icon", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_WrittenFiles_When_DeleteAll_Then_RemovesFolderAndWritesAgainNextTime()
    {
        var files = Create();
        files.GetOrCreate(AppId, WriteBytes);

        files.DeleteAll();

        Assert.False(Directory.Exists(Folder));
        Assert.Contains(_log.Messages, m => m.Contains("Toast icons deleted", StringComparison.Ordinal));
        var writes = 0;
        var path = files.GetOrCreate(AppId, s => { writes++; return WriteBytes(s); });
        Assert.Equal(1, writes);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void Given_MissingFolder_When_DeleteAll_Then_DoesNothing()
    {
        Create().DeleteAll();

        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_FileInUse_When_DeleteAll_Then_LogsAndDoesNotThrow()
    {
        var files = Create();
        Directory.CreateDirectory(Folder);
        _holders.Add(new FileStream(Path.Combine(Folder, "busy.png"), FileMode.Create, FileAccess.Write, FileShare.None));

        files.DeleteAll();

        Assert.Contains(_log.Messages, m => m.Contains("Could not delete the toast icons", StringComparison.Ordinal));
        Assert.NotEmpty(_log.Exceptions);
    }
}
