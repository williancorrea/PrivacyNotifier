using CamMicIndicator.Core.Threading;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Threading;

public class MtaWorkerThreadTests
{
    private readonly RecordingDebugLog _log = new();

    private MtaWorkerThread Create(string name = "Test.Worker") => new(name, _log);

    private static TaskCompletionSource<T> NewSource<T>() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public void Given_EmptyName_When_Constructed_Then_Throws()
    {
        Assert.Throws<ArgumentException>(() => new MtaWorkerThread(string.Empty, _log));
    }

    [Fact]
    public void Given_NullName_When_Constructed_Then_Throws()
    {
        Assert.ThrowsAny<ArgumentException>(() => new MtaWorkerThread(null!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new MtaWorkerThread("Test.Worker", null!));
    }

    [Fact]
    public void Given_Worker_When_WorkRuns_Then_ThreadIsMtaBackgroundAndNamed()
    {
        using var worker = Create("Test.Named");
        var info = NewSource<(ApartmentState Apartment, bool Background, string? Name)>();

        worker.Post(() =>
            info.SetResult((Thread.CurrentThread.GetApartmentState(), Thread.CurrentThread.IsBackground, Thread.CurrentThread.Name)));

        var result = Waiting.For(info.Task);
        Assert.Equal(ApartmentState.MTA, result.Apartment);
        Assert.True(result.Background);
        Assert.Equal("Test.Named", result.Name);
    }

    [Fact]
    public void Given_PostedWork_When_Run_Then_PreservesOrder()
    {
        using var worker = Create();
        var order = new List<int>();
        var done = NewSource<bool>();

        for (var i = 0; i < 20; i++)
        {
            var value = i;
            worker.Post(() => order.Add(value));
        }

        worker.Post(() => done.SetResult(true));

        Waiting.For(done.Task);
        Assert.Equal(Enumerable.Range(0, 20), order);
    }

    [Fact]
    public void Given_Invoke_When_WorkCompletes_Then_ReturnsAfterItRanOnTheWorkerThread()
    {
        using var worker = Create();
        var ran = false;
        var onWorker = false;

        worker.Invoke(() =>
        {
            ran = true;
            onWorker = worker.IsCurrentThread;
        });

        Assert.True(ran);
        Assert.True(onWorker);
        Assert.False(worker.IsCurrentThread);
    }

    [Fact]
    public void Given_InvokeWorkThrows_When_Invoked_Then_RethrowsTheSameException()
    {
        using var worker = Create();
        var failure = new InvalidOperationException("boom");

        var thrown = Assert.Throws<InvalidOperationException>(() => worker.Invoke(() => throw failure));

        Assert.Same(failure, thrown);
        worker.Invoke(() => { });
    }

    [Fact]
    public void Given_InvokeFromWorkerThread_When_Called_Then_RunsInline()
    {
        using var worker = Create();
        var outerThread = 0;
        var innerThread = 0;

        worker.Invoke(() =>
        {
            outerThread = Environment.CurrentManagedThreadId;
            worker.Invoke(() => innerThread = Environment.CurrentManagedThreadId);
        });

        Assert.NotEqual(0, outerThread);
        Assert.Equal(outerThread, innerThread);
    }

    [Fact]
    public void Given_NullWork_When_PostedOrInvoked_Then_ThrowsArgumentNullException()
    {
        using var worker = Create();

        Assert.Throws<ArgumentNullException>(() => worker.Post(null!));
        Assert.Throws<ArgumentNullException>(() => worker.Invoke(null!));
    }

    [Fact]
    public void Given_DisposedWorker_When_Posted_Then_WorkIsIgnored()
    {
        var worker = Create();
        worker.Dispose();
        var ran = false;

        worker.Post(() => ran = true);

        Assert.False(ran);
    }

    [Fact]
    public void Given_DisposedWorker_When_Invoked_Then_ThrowsObjectDisposedException()
    {
        var worker = Create();
        worker.Dispose();
        var ran = false;

        Assert.Throws<ObjectDisposedException>(() => worker.Invoke(() => ran = true));

        Assert.False(ran);
    }

    [Fact]
    public void Given_QueuedWork_When_Disposed_Then_DrainsTheQueueBeforeReturning()
    {
        var worker = Create();
        using var gate = new ManualResetEventSlim();
        var started = NewSource<bool>();
        var ran = new List<int>();

        worker.Post(() =>
        {
            started.SetResult(true);
            Assert.True(gate.Wait(Waiting.FailureGuard), "The gate was not released in time.");
            ran.Add(1);
        });
        Waiting.For(started.Task);
        worker.Post(() => ran.Add(2));
        worker.Post(() => ran.Add(3));
        var disposing = Task.Run(worker.Dispose);

        gate.Set();
        Waiting.For(disposing);

        Assert.Equal([1, 2, 3], ran);
    }

    [Fact]
    public void Given_DisposedWorker_When_DisposedAgain_Then_DoesNothing()
    {
        var worker = Create();
        worker.Dispose();

        worker.Dispose();

        Assert.Throws<ObjectDisposedException>(() => worker.Invoke(() => { }));
    }

    [Fact]
    public void Given_DisposeCalledOnTheWorkerThread_When_Run_Then_DoesNotDeadlockAndWorkerIsDisposed()
    {
        var worker = Create();
        var disposed = NewSource<bool>();

        worker.Post(() =>
        {
            worker.Dispose();
            disposed.SetResult(true);
        });

        Waiting.For(disposed.Task);
        Assert.Throws<ObjectDisposedException>(() => worker.Invoke(() => { }));
    }

    [Fact]
    public void Given_PostedWorkThrows_When_Run_Then_LogsAndKeepsRunning()
    {
        using var worker = Create("Test.Throwing");
        var next = NewSource<bool>();

        worker.Post(() => throw new InvalidOperationException("posted boom"));
        worker.Post(() => next.SetResult(true));

        Waiting.For(next.Task);
        Assert.Contains(_log.Exceptions, e => e.Message == "posted boom");
        Assert.Contains(_log.Messages, m => m.Contains("Test.Throwing", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_CallerThread_When_IsCurrentThreadRead_Then_IsFalse()
    {
        using var worker = Create();

        Assert.False(worker.IsCurrentThread);
    }
}
