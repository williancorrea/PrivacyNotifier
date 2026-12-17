using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.History;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.History;

public sealed class JsonLinesUsageHistoryStoreTests : IDisposable
{
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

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

    private string FilePath => Path.Combine(_root, "data", "history.jsonl");

    private JsonLinesUsageHistoryStore Create() => new(FilePath, _log);

    private static UsageRecord Record(string appId, int endDay, DeviceKind kind = DeviceKind.Camera) =>
        new(kind, appId, "Name of " + appId, Start, Start.AddDays(endDay));

    private void WriteLines(params string[] lines)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllLines(FilePath, lines);
    }

    private FileStream Lock(string path, FileAccess access, FileShare share)
    {
        var stream = new FileStream(path, FileMode.Open, access, share);
        _holders.Add(stream);
        return stream;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Given_BlankPath_When_Constructing_Then_ThrowsArgumentException(string? path)
    {
        Assert.ThrowsAny<ArgumentException>(() => new JsonLinesUsageHistoryStore(path!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Constructing_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new JsonLinesUsageHistoryStore(FilePath, null!));
    }

    [Fact]
    public void Given_Path_When_ReadingPaths_Then_TemporaryFileIsNextToIt()
    {
        var store = Create();

        Assert.Equal(FilePath, store.FilePath);
        Assert.Equal(FilePath + ".tmp", store.TemporaryFilePath);
    }

    [Fact]
    public void Given_NullRecords_When_Append_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().Append(null!));
    }

    [Fact]
    public void Given_NoFile_When_Reading_Then_HasNoRecordsAndReadAllIsEmpty()
    {
        var store = Create();

        Assert.False(store.HasRecords);
        Assert.Empty(store.ReadAll());
        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_EmptyList_When_Append_Then_ReturnsTrueWithoutFileOrChanged()
    {
        var store = Create();
        var changed = 0;
        store.Changed += (_, _) => changed++;

        Assert.True(store.Append([]));

        Assert.False(File.Exists(FilePath));
        Assert.False(store.HasRecords);
        Assert.Equal(0, changed);
    }

    [Fact]
    public void Given_NoFolder_When_Append_Then_CreatesFolderAndFileAndRaisesChanged()
    {
        var store = Create();
        var changed = 0;
        store.Changed += (_, _) => changed++;

        Assert.True(store.Append([Record("a", 1)]));

        Assert.True(File.Exists(FilePath));
        Assert.True(store.HasRecords);
        Assert.Equal(1, changed);
        var line = Assert.Single(File.ReadAllLines(FilePath));
        Assert.StartsWith("{\"kind\":\"Camera\",\"appId\":\"a\"", line, StringComparison.Ordinal);
    }

    [Fact]
    public void Given_ExistingRecords_When_AppendMore_Then_KeepsOrderAndRoundTrips()
    {
        var store = Create();
        var first = Record("a", 1);
        var second = Record("b", 2, DeviceKind.Microphone);
        var third = Record("c", 3);

        store.Append([first]);
        store.Append([second, third]);

        Assert.Equal([first, second, third], store.ReadAll());
        Assert.False(File.ReadAllText(FilePath).StartsWith('﻿'));
    }

    [Fact]
    public void Given_NoSubscriber_When_Append_Then_DoesNotThrow()
    {
        Assert.True(Create().Append([Record("a", 1)]));
    }

    [Fact]
    public void Given_LockedFile_When_Append_Then_LogsAndReturnsFalseWithoutChanged()
    {
        var store = Create();
        store.Append([Record("a", 1)]);
        var changed = 0;
        store.Changed += (_, _) => changed++;
        Lock(FilePath, FileAccess.ReadWrite, FileShare.None);

        var result = store.Append([Record("b", 2)]);

        Assert.False(result);
        Assert.Equal(0, changed);
        Assert.Contains(_log.Messages, m => m.StartsWith("Could not add 1 record(s)", StringComparison.Ordinal));
        Assert.Single(_log.Exceptions);
    }

    [Fact]
    public void Given_PathOfARoot_When_Append_Then_ReturnsFalse()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        var store = new JsonLinesUsageHistoryStore(root, _log);

        Assert.False(store.Append([Record("a", 1)]));
    }

    [Fact]
    public void Given_LockedFile_When_ReadAll_Then_LogsAndReturnsEmpty()
    {
        var store = Create();
        store.Append([Record("a", 1)]);
        Lock(FilePath, FileAccess.ReadWrite, FileShare.None);

        Assert.Empty(store.ReadAll());

        Assert.Contains(_log.Messages, m => m.StartsWith("Could not read the history", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_BlankAndUnreadableLines_When_ReadAll_Then_SkipsThemAndLogsCount()
    {
        const string valid = "{\"kind\":\"Microphone\",\"appId\":\"a\",\"displayName\":\"A\",\"startUtc\":\"2026-12-01T10:00:00Z\",\"endUtc\":\"2026-12-01T11:00:00Z\"}";
        WriteLines(
            valid,
            string.Empty,
            "   ",
            "{ not json",
            "[1]",
            "null",
            "{\"kind\":\"Camera\",\"displayName\":\"A\",\"startUtc\":\"2026-12-01T10:00:00Z\",\"endUtc\":\"2026-12-01T11:00:00Z\"}",
            "{\"kind\":\"Camera\",\"appId\":\"\",\"displayName\":\"A\",\"startUtc\":\"2026-12-01T10:00:00Z\",\"endUtc\":\"2026-12-01T11:00:00Z\"}",
            "{\"kind\":\"Camera\",\"appId\":\"a\",\"displayName\":null,\"startUtc\":\"2026-12-01T10:00:00Z\",\"endUtc\":\"2026-12-01T11:00:00Z\"}",
            "{\"kind\":\"Screen\",\"appId\":\"a\",\"displayName\":\"A\",\"startUtc\":\"2026-12-01T10:00:00Z\",\"endUtc\":\"2026-12-01T11:00:00Z\"}",
            "{\"kind\":7,\"appId\":\"a\",\"displayName\":\"A\",\"startUtc\":\"2026-12-01T10:00:00Z\",\"endUtc\":\"2026-12-01T11:00:00Z\"}",
            "{\"kind\":\"7\",\"appId\":\"a\",\"displayName\":\"A\",\"startUtc\":\"2026-12-01T10:00:00Z\",\"endUtc\":\"2026-12-01T11:00:00Z\"}");
        var store = Create();

        var records = store.ReadAll();

        var record = Assert.Single(records);
        Assert.Equal(DeviceKind.Microphone, record.Kind);
        Assert.Equal("A", record.DisplayName);
        Assert.Contains(_log.Messages, m => m.StartsWith("History: 9 unreadable line(s) skipped", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_NothingOld_When_RemoveEndedBefore_Then_ReturnsZeroWithoutChangedOrRewrite()
    {
        var store = Create();
        store.Append([Record("a", 5), Record("b", 6)]);
        var changed = 0;
        store.Changed += (_, _) => changed++;
        var before = File.ReadAllText(FilePath);

        var removed = store.RemoveEndedBefore(Start.AddDays(5));

        Assert.Equal(0, removed);
        Assert.Equal(0, changed);
        Assert.Equal(before, File.ReadAllText(FilePath));
        Assert.False(File.Exists(store.TemporaryFilePath));
    }

    [Fact]
    public void Given_SomeOld_When_RemoveEndedBefore_Then_KeepsTheOthersAndRaisesChanged()
    {
        var store = Create();
        store.Append([Record("old", 1), Record("keep", 5), Record("older", 2), Record("edge", 4)]);
        var changed = 0;
        store.Changed += (_, _) => changed++;

        var removed = store.RemoveEndedBefore(Start.AddDays(4));

        Assert.Equal(2, removed);
        Assert.Equal(1, changed);
        Assert.Equal(["keep", "edge"], store.ReadAll().Select(r => r.AppId));
        Assert.False(File.Exists(store.TemporaryFilePath));
        Assert.Contains(_log.Messages, m => m == "History retention removed 2 record(s).");
    }

    [Fact]
    public void Given_NoSubscriber_When_RemoveEndedBefore_Then_DoesNotThrow()
    {
        var store = Create();
        store.Append([Record("a", 1), Record("b", 5)]);

        Assert.Equal(1, store.RemoveEndedBefore(Start.AddDays(3)));
    }

    [Fact]
    public void Given_AllOld_When_RemoveEndedBefore_Then_DeletesTheFile()
    {
        var store = Create();
        store.Append([Record("a", 1), Record("b", 2)]);
        var changed = 0;
        store.Changed += (_, _) => changed++;

        var removed = store.RemoveEndedBefore(Start.AddDays(10));

        Assert.Equal(2, removed);
        Assert.Equal(1, changed);
        Assert.False(File.Exists(FilePath));
        Assert.False(store.HasRecords);
    }

    [Fact]
    public void Given_NoFile_When_RemoveEndedBefore_Then_ReturnsZero()
    {
        Assert.Equal(0, Create().RemoveEndedBefore(Start));
    }

    [Fact]
    public void Given_FileInUse_When_RemoveSome_Then_KeepsFileLogsAndReturnsZero()
    {
        var store = Create();
        store.Append([Record("old", 1), Record("keep", 5)]);
        var changed = 0;
        store.Changed += (_, _) => changed++;
        var before = File.ReadAllText(FilePath);
        Lock(FilePath, FileAccess.Read, FileShare.Read);

        var removed = store.RemoveEndedBefore(Start.AddDays(3));

        Assert.Equal(0, removed);
        Assert.Equal(0, changed);
        Assert.Equal(before, File.ReadAllText(FilePath));
        Assert.False(File.Exists(store.TemporaryFilePath));
        Assert.Contains(_log.Messages, m => m.StartsWith("Could not apply the history retention", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_FileInUse_When_RemoveAll_Then_ReturnsZeroAndKeepsFile()
    {
        var store = Create();
        store.Append([Record("old", 1)]);
        Lock(FilePath, FileAccess.Read, FileShare.Read);

        var removed = store.RemoveEndedBefore(Start.AddDays(3));

        Assert.Equal(0, removed);
        Assert.True(File.Exists(FilePath));
        Assert.Contains(_log.Messages, m => m.StartsWith("Could not apply the history retention", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_UnremovableTemporaryFile_When_RemoveSome_Then_LogsBothFailures()
    {
        var store = Create();
        store.Append([Record("old", 1), Record("keep", 5)]);
        Directory.CreateDirectory(store.TemporaryFilePath);

        var removed = store.RemoveEndedBefore(Start.AddDays(3));

        Assert.Equal(0, removed);
        Assert.Contains(_log.Messages, m => m.StartsWith("Could not apply the history retention", StringComparison.Ordinal));
        Assert.Contains(_log.Messages, m => m.StartsWith("Could not delete the temporary history file", StringComparison.Ordinal));
        Assert.Equal(2, store.ReadAll().Count);
    }

    [Fact]
    public void Given_Records_When_DeleteAll_Then_RemovesFileAndRaisesChanged()
    {
        var store = Create();
        store.Append([Record("a", 1)]);
        File.WriteAllText(store.TemporaryFilePath, "left over");
        var changed = 0;
        store.Changed += (_, _) => changed++;

        Assert.True(store.DeleteAll());

        Assert.False(File.Exists(FilePath));
        Assert.False(File.Exists(store.TemporaryFilePath));
        Assert.False(store.HasRecords);
        Assert.Equal(1, changed);
        Assert.Contains(_log.Messages, m => m == "History deleted.");
    }

    [Fact]
    public void Given_FolderWithoutFile_When_DeleteAll_Then_ReturnsTrue()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

        Assert.True(Create().DeleteAll());
    }

    [Fact]
    public void Given_MissingFolder_When_DeleteAll_Then_ReturnsTrueWithoutFailure()
    {
        var store = Create();

        Assert.True(store.DeleteAll());

        Assert.DoesNotContain(_log.Messages, m => m.StartsWith("Could not delete the history", StringComparison.Ordinal));
        Assert.False(Directory.Exists(Path.GetDirectoryName(FilePath)));
    }

    [Fact]
    public void Given_LockedFile_When_DeleteAll_Then_LogsAndReturnsFalseWithoutChanged()
    {
        var store = Create();
        store.Append([Record("a", 1)]);
        var changed = 0;
        store.Changed += (_, _) => changed++;
        Lock(FilePath, FileAccess.Read, FileShare.Read);

        Assert.False(store.DeleteAll());

        Assert.Equal(0, changed);
        Assert.True(File.Exists(FilePath));
        Assert.Contains(_log.Messages, m => m.StartsWith("Could not delete the history", StringComparison.Ordinal));
    }
}
