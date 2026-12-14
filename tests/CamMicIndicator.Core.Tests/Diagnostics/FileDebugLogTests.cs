using System.Text.RegularExpressions;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Diagnostics;

public sealed class FileDebugLogTests : IDisposable
{
    private static readonly DateTimeOffset FixedTime = new(2026, 1, 2, 3, 4, 5, 678, TimeSpan.Zero);

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "CamMicIndicatorTests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string LogPath => Path.Combine(_directory, "logs", "debug.log");

    private FileDebugLog CreateLog(string? path = null) => new(path ?? LogPath, new FakeTimeProvider(FixedTime));

    [Fact]
    public void Given_Log_When_ReadProperties_Then_IsEnabledAndPreviousPathHasOldSuffix()
    {
        var log = CreateLog();

        Assert.True(log.IsEnabled);
        Assert.Equal(LogPath + ".old", log.PreviousFilePath);
    }

    [Fact]
    public void Given_MissingDirectory_When_Write_Then_CreatesDirectoryAndFormatsLine()
    {
        var log = CreateLog();

        log.Write("hello");

        var expected = $"2026-01-02 03:04:05.678 [{Environment.CurrentManagedThreadId}] hello{Environment.NewLine}";
        Assert.Equal(expected, File.ReadAllText(LogPath));
    }

    [Fact]
    public void Given_Exception_When_Write_Then_LineContainsMessageAndExceptionText()
    {
        var log = CreateLog();

        log.Write("failed", new InvalidOperationException("boom"));

        var text = File.ReadAllText(LogPath);
        Assert.Contains("failed", text);
        Assert.Contains("System.InvalidOperationException: boom", text);
    }

    [Fact]
    public void Given_TwoWrites_When_Read_Then_LinesAreAppended()
    {
        var log = CreateLog();

        log.Write("first");
        log.Write("second");

        var lines = File.ReadAllLines(LogPath);
        Assert.Equal(2, lines.Length);
        Assert.EndsWith("first", lines[0]);
        Assert.EndsWith("second", lines[1]);
    }

    [Fact]
    public void Given_DefaultTimeProvider_When_Write_Then_LineStartsWithTimestamp()
    {
        var log = new FileDebugLog(LogPath);

        log.Write("hello");

        Assert.Matches(new Regex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3} \[\d+\] hello"), File.ReadAllText(LogPath));
    }

    [Fact]
    public void Given_FileBelowLimit_When_Write_Then_DoesNotRotate()
    {
        var log = CreateLog();
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
        File.WriteAllBytes(LogPath, new byte[FileDebugLog.MaxBytes - 1]);

        log.Write("hello");

        Assert.False(File.Exists(log.PreviousFilePath));
        Assert.True(new FileInfo(LogPath).Length > FileDebugLog.MaxBytes - 1);
    }

    [Fact]
    public void Given_FileAtLimit_When_Write_Then_RotatesToOldAndStartsNewFile()
    {
        var log = CreateLog();
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
        File.WriteAllBytes(LogPath, new byte[FileDebugLog.MaxBytes]);

        log.Write("hello");

        Assert.Equal(FileDebugLog.MaxBytes, new FileInfo(log.PreviousFilePath).Length);
        Assert.EndsWith($"hello{Environment.NewLine}", File.ReadAllText(LogPath));
        Assert.True(new FileInfo(LogPath).Length < 200);
    }

    [Fact]
    public void Given_ExistingOldFile_When_Rotate_Then_OldFileIsReplaced()
    {
        var log = CreateLog();
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
        File.WriteAllText(log.PreviousFilePath, "stale");
        File.WriteAllBytes(LogPath, new byte[FileDebugLog.MaxBytes + 10]);

        log.Write("hello");

        Assert.Equal(FileDebugLog.MaxBytes + 10, new FileInfo(log.PreviousFilePath).Length);
    }

    [Fact]
    public void Given_DirectoryPathBlockedByFile_When_Write_Then_IOExceptionIsSwallowed()
    {
        Directory.CreateDirectory(_directory);
        var blocker = Path.Combine(_directory, "blocker");
        File.WriteAllText(blocker, "not a directory");
        var log = CreateLog(Path.Combine(blocker, "debug.log"));

        var exception = Record.Exception(() => log.Write("hello"));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_LogPathIsADirectory_When_Write_Then_UnauthorizedAccessIsSwallowed()
    {
        var path = Path.Combine(_directory, "debug.log");
        Directory.CreateDirectory(path);
        var log = CreateLog(path);

        var exception = Record.Exception(() => log.Write("hello", new InvalidOperationException("boom")));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_PathWithInvalidCharacter_When_Write_Then_OtherExceptionsPropagate()
    {
        var log = CreateLog(Path.Combine(_directory, "bad\0name", "debug.log"));

        Assert.ThrowsAny<ArgumentException>(() => log.Write("hello"));
    }
}
