using PocDetection.Tests.Support;

namespace PocDetection.Tests;

public sealed class ConsentStoreWatcherTests : IDisposable
{
    private const string WebcamWatch = @"HKCU\webcam";

    private static readonly TimeSpan ShortPoll = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan LongPoll = TimeSpan.FromSeconds(10);

    private readonly TestRegistry _registry = new();
    private readonly LineWriter _writer = new();
    private readonly Output _output;
    private readonly ManualResetEvent _cancel = new(initialState: false);

    public ConsentStoreWatcherTests()
    {
        _output = new Output(_writer, useColors: false, logPath: null);
    }

    public void Dispose()
    {
        _cancel.Dispose();
        _output.Dispose();
        _registry.Dispose();
    }

    private ConsentStoreWatcher CreateWatcher() => new(_registry.Location, _output);

    [Fact]
    public void Given_NothingChanges_When_WaitForChange_Then_ReturnsPollTrigger()
    {
        _registry.CreateKey(TestRegistry.CapabilityPath("webcam"));
        using var watcher = CreateWatcher();

        Assert.Equal(ConsentStoreWatcher.PollTrigger, watcher.WaitForChange(ShortPoll, _cancel));
        Assert.True(_writer.Contains($"Watching {WebcamWatch}"));
    }

    [Fact]
    public void Given_CancelIsSet_When_WaitForChange_Then_ReturnsNull()
    {
        using var watcher = CreateWatcher();
        _cancel.Set();

        Assert.Null(watcher.WaitForChange(LongPoll, _cancel));
    }

    [Fact]
    public void Given_WatchedKeyChanges_When_WaitForChange_Then_ReturnsTheKeyAndKeepsWatching()
    {
        _registry.CreateKey(TestRegistry.CapabilityPath("webcam"));
        using var watcher = CreateWatcher();
        watcher.WaitForChange(ShortPoll, _cancel);

        _registry.SetTimes(TestRegistry.PackagedPath("webcam", "app"), 1, 0);
        var first = watcher.WaitForChange(LongPoll, _cancel);
        _registry.SetTimes(TestRegistry.PackagedPath("webcam", "app"), 1, 2);
        var second = watcher.WaitForChange(LongPoll, _cancel);

        Assert.Equal(WebcamWatch, first);
        Assert.Equal(WebcamWatch, second);
        Assert.Equal(1, _writer.Count($"Watching {WebcamWatch}"));
    }

    [Fact]
    public void Given_MissingKey_When_WaitForChangeTwice_Then_ReportsItOnce()
    {
        using var watcher = CreateWatcher();

        watcher.WaitForChange(ShortPoll, _cancel);
        watcher.WaitForChange(ShortPoll, _cancel);

        Assert.Equal(1, _writer.Count($"{WebcamWatch} does not exist"));
    }

    [Fact]
    public void Given_MissingKeyCreatedLater_When_WaitForChange_Then_StartsWatchingIt()
    {
        using var watcher = CreateWatcher();
        watcher.WaitForChange(ShortPoll, _cancel);

        _registry.CreateKey(TestRegistry.CapabilityPath("webcam"));
        watcher.WaitForChange(ShortPoll, _cancel);

        Assert.True(_writer.Contains($"Watching {WebcamWatch}"));
    }

    [Fact]
    public void Given_WatchedKeyDeleted_When_WaitForChange_Then_WarnsAndRetriesLater()
    {
        _registry.CreateKey(TestRegistry.CapabilityPath("webcam"));
        using var watcher = CreateWatcher();
        watcher.WaitForChange(ShortPoll, _cancel);

        _registry.DeleteKey(TestRegistry.CapabilityPath("webcam"));
        var trigger = watcher.WaitForChange(LongPoll, _cancel);
        watcher.WaitForChange(ShortPoll, _cancel);

        Assert.Equal(WebcamWatch, trigger);
        Assert.True(_writer.Contains($"WARN Cannot watch {WebcamWatch}"));
        Assert.True(_writer.Contains($"{WebcamWatch} does not exist"));
    }

    [Fact]
    public void Given_UnreadableKey_When_WaitForChange_Then_Warns()
    {
        _registry.DenyRead(TestRegistry.CapabilityPath("webcam"));
        using var watcher = CreateWatcher();

        watcher.WaitForChange(ShortPoll, _cancel);

        Assert.True(_writer.Contains($"WARN Cannot open {WebcamWatch}"));
    }
}
