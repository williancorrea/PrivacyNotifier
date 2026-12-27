using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Diagnostics;

public class UnhandledExceptionPolicyTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly RecordingDebugLog _log = new();
    private readonly ManualTimeProvider _time = new(Start);

    private UnhandledExceptionPolicy CreatePolicy(int maxFailures = 3) => new(_log, _time, maxFailures, Window);

    [Fact]
    public void Given_NullLog_When_Construct_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new UnhandledExceptionPolicy(null!, _time, 1, Window));
    }

    [Fact]
    public void Given_NullTimeProvider_When_Construct_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new UnhandledExceptionPolicy(_log, null!, 1, Window));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_MaxFailuresBelowOne_When_Construct_Then_ThrowsArgumentOutOfRangeException(int maxFailures)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UnhandledExceptionPolicy(_log, _time, maxFailures, Window));
    }

    [Fact]
    public void Given_ZeroWindow_When_Construct_Then_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UnhandledExceptionPolicy(_log, _time, 1, TimeSpan.Zero));
    }

    [Fact]
    public void Given_NegativeWindow_When_Construct_Then_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new UnhandledExceptionPolicy(_log, _time, 1, TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void Given_MaxFailuresOne_When_Construct_Then_DoesNotThrow()
    {
        var exception = Record.Exception(() => new UnhandledExceptionPolicy(_log, _time, 1, Window));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_Defaults_When_Read_Then_HaveExpectedValues()
    {
        Assert.Equal(5, UnhandledExceptionPolicy.DefaultMaxFailures);
        Assert.Equal(TimeSpan.FromMinutes(1), UnhandledExceptionPolicy.DefaultWindow);
    }

    [Fact]
    public void Given_NullException_When_OnUiThreadException_Then_ThrowsArgumentNullException()
    {
        var policy = CreatePolicy();

        Assert.Throws<ArgumentNullException>(() => policy.OnUiThreadException(null!));
    }

    [Fact]
    public void Given_FailuresUpToMax_When_OnUiThreadException_Then_ReturnsTrueAndLogsKeepsRunning()
    {
        var policy = CreatePolicy(3);
        var exception = new InvalidOperationException("boom");

        var results = new[]
        {
            policy.OnUiThreadException(exception),
            policy.OnUiThreadException(exception),
            policy.OnUiThreadException(exception),
        };

        Assert.All(results, Assert.True);
        Assert.Equal(3, _log.Messages.Count);
        Assert.All(_log.Messages, m => Assert.Contains("the app keeps running", m));
        Assert.Contains("(3 within", _log.Messages[2]);
        Assert.All(_log.Exceptions, e => Assert.Same(exception, e));
    }

    [Fact]
    public void Given_FailureBeyondMax_When_OnUiThreadException_Then_ReturnsFalseAndLogsClosing()
    {
        var policy = CreatePolicy(2);
        var exception = new InvalidOperationException("boom");
        policy.OnUiThreadException(exception);
        policy.OnUiThreadException(exception);

        var result = policy.OnUiThreadException(exception);

        Assert.False(result);
        Assert.Equal(3, _log.Messages.Count);
        Assert.Contains("closing the app", _log.Messages[2]);
        Assert.Contains("(3 within", _log.Messages[2]);
        Assert.Equal(3, _log.Exceptions.Count);
        Assert.Same(exception, _log.Exceptions[2]);
    }

    [Fact]
    public void Given_FailureJustInsideWindow_When_OnUiThreadException_Then_StillCountsAgainstLimit()
    {
        var policy = CreatePolicy(1);
        policy.OnUiThreadException(new InvalidOperationException());
        _time.Advance(Window - TimeSpan.FromMilliseconds(1));

        var result = policy.OnUiThreadException(new InvalidOperationException());

        Assert.False(result);
    }

    [Fact]
    public void Given_FailureExactlyAtWindowBoundary_When_OnUiThreadException_Then_OldFailureIsExpired()
    {
        var policy = CreatePolicy(1);
        policy.OnUiThreadException(new InvalidOperationException());
        _time.Advance(Window);

        var result = policy.OnUiThreadException(new InvalidOperationException());

        Assert.True(result);
        Assert.Contains("(1 within", _log.Messages[1]);
    }

    [Fact]
    public void Given_OnlyOldestFailuresExpired_When_OnUiThreadException_Then_PrunesJustThose()
    {
        var policy = CreatePolicy(5);
        policy.OnUiThreadException(new InvalidOperationException());
        _time.Advance(TimeSpan.FromSeconds(30));
        policy.OnUiThreadException(new InvalidOperationException());
        _time.Advance(TimeSpan.FromSeconds(30));

        var result = policy.OnUiThreadException(new InvalidOperationException());

        Assert.True(result);
        Assert.Contains("(2 within", _log.Messages[2]);
    }

    [Fact]
    public void Given_PolicyReturnedFalse_When_WindowPasses_Then_ReturnsTrueAgain()
    {
        var policy = CreatePolicy(1);
        policy.OnUiThreadException(new InvalidOperationException());
        Assert.False(policy.OnUiThreadException(new InvalidOperationException()));

        _time.Advance(Window + TimeSpan.FromSeconds(1));
        var result = policy.OnUiThreadException(new InvalidOperationException());

        Assert.True(result);
    }

    [Fact]
    public void Given_ManyThreadsAtOnce_When_OnUiThreadException_Then_ExactlyMaxCallsReturnTrue()
    {
        const int maxFailures = 5;
        const int threads = 32;
        var policy = CreatePolicy(maxFailures);
        var exception = new InvalidOperationException("boom");
        var trueCount = 0;

        // Dedicated threads: blocking this many thread-pool threads on the barrier starves the tests running in parallel
        // on machines with few cores, where the pool only adds about one thread per second.
        using var barrier = new Barrier(threads);
        var workers = Enumerable.Range(0, threads).Select(_ => new Thread(() =>
        {
            barrier.SignalAndWait();
            if (policy.OnUiThreadException(exception))
            {
                Interlocked.Increment(ref trueCount);
            }
        })).ToList();

        workers.ForEach(w => w.Start());
        foreach (var worker in workers)
        {
            Assert.True(worker.Join(Waiting.FailureGuard), "A worker thread did not finish in time.");
        }

        Assert.Equal(maxFailures, trueCount);
        Assert.Equal(threads, _log.Messages.Count);
    }

    [Fact]
    public void Given_NullException_When_OnUnobservedTaskException_Then_ThrowsArgumentNullException()
    {
        var policy = CreatePolicy();

        Assert.Throws<ArgumentNullException>(() => policy.OnUnobservedTaskException(null!));
    }

    [Fact]
    public void Given_Exception_When_OnUnobservedTaskException_Then_LogsWithException()
    {
        var policy = CreatePolicy();
        var exception = new InvalidOperationException("boom");

        policy.OnUnobservedTaskException(exception);

        Assert.Single(_log.Messages);
        Assert.Contains("Unobserved task exception", _log.Messages[0]);
        Assert.Same(exception, Assert.Single(_log.Exceptions));
    }

    [Theory]
    [InlineData(true, "terminating=True")]
    [InlineData(false, "terminating=False")]
    public void Given_ExceptionObject_When_OnProcessException_Then_LogsWithExceptionAndTerminatingFlag(
        bool isTerminating,
        string expected)
    {
        var policy = CreatePolicy();
        var exception = new InvalidOperationException("boom");

        policy.OnProcessException(exception, isTerminating);

        Assert.Contains(expected, Assert.Single(_log.Messages));
        Assert.Same(exception, Assert.Single(_log.Exceptions));
    }

    [Fact]
    public void Given_NonExceptionObject_When_OnProcessException_Then_LogsItsToStringWithoutException()
    {
        var policy = CreatePolicy();

        policy.OnProcessException("weird failure", true);

        var message = Assert.Single(_log.Messages);
        Assert.Contains("terminating=True", message);
        Assert.Contains("weird failure", message);
        Assert.Empty(_log.Exceptions);
    }

    [Fact]
    public void Given_NullObject_When_OnProcessException_Then_LogsNullWithoutException()
    {
        var policy = CreatePolicy();

        policy.OnProcessException(null, false);

        var message = Assert.Single(_log.Messages);
        Assert.Contains("terminating=False", message);
        Assert.Contains("null", message);
        Assert.Empty(_log.Exceptions);
    }
}
