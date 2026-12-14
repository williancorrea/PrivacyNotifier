using System.IO.Pipes;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Startup;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Startup;

public class SingleInstanceGuardTests
{
    private static readonly TimeSpan ShortTimeout = TimeSpan.FromMilliseconds(200);

    private readonly string _mutexName = @"Local\CamMicIndicatorTests." + Guid.NewGuid().ToString("N");
    private readonly string _pipeName = "CamMicIndicatorTests." + Guid.NewGuid().ToString("N");
    private readonly RecordingDebugLog _log = new();

    private SingleInstanceGuard CreateGuard(IDebugLog? log = null) => new(_mutexName, _pipeName, log ?? _log);

    [Fact]
    public void Given_NoOtherInstance_When_TryAcquire_Then_ReturnsTrue()
    {
        using var guard = CreateGuard();

        Assert.True(guard.TryAcquire());
    }

    [Fact]
    public void Given_AlreadyAcquired_When_TryAcquireAgain_Then_ReturnsTrue()
    {
        using var guard = CreateGuard();
        guard.TryAcquire();

        Assert.True(guard.TryAcquire());
    }

    [Fact]
    public void Given_DisposedGuard_When_TryAcquire_Then_ThrowsObjectDisposed()
    {
        var guard = CreateGuard();
        guard.Dispose();

        Assert.Throws<ObjectDisposedException>(() => guard.TryAcquire());
    }

    [Fact]
    public void Given_FirstInstanceRunning_When_SecondGuardTryAcquire_Then_ReturnsFalse()
    {
        using var first = CreateGuard();
        Assert.True(first.TryAcquire());
        using var second = CreateGuard();

        var acquired = Waiting.OnNewThread(second.TryAcquire);

        Assert.False(acquired);
    }

    [Fact]
    public void Given_FirstInstanceRunning_When_SecondGuardTrySend_Then_FirstReceivesCommand()
    {
        using var first = CreateGuard();
        var received = new TaskCompletionSource<InstanceCommand>(TaskCreationOptions.RunContinuationsAsynchronously);
        first.CommandReceived += command => received.TrySetResult(command);
        Assert.True(first.TryAcquire());
        using var second = CreateGuard();

        var sent = second.TrySend(InstanceCommand.ShowSettings, Waiting.FailureGuard);

        Assert.True(sent);
        Assert.Equal(InstanceCommand.ShowSettings, Waiting.For(received.Task));
        Assert.Contains(_log.Messages, m => m.Contains("Received 'ShowSettings'"));
    }

    [Fact]
    public void Given_NoSubscriber_When_CommandArrives_Then_ItIsLoggedAndIgnored()
    {
        using var guard = CreateGuard();
        Assert.True(guard.TryAcquire());

        Assert.True(guard.TrySend(InstanceCommand.ShowSettings, Waiting.FailureGuard));

        Waiting.For(_log.WaitForAsync(m => m.Contains("Received 'ShowSettings'")));
    }

    [Fact]
    public void Given_NoServer_When_TrySend_Then_ReturnsFalseAndLogs()
    {
        using var guard = CreateGuard();

        var sent = guard.TrySend(InstanceCommand.ShowSettings, ShortTimeout);

        Assert.False(sent);
        Assert.Contains(_log.Messages, m => m.Contains("Could not send 'ShowSettings'"));
        Assert.Single(_log.Exceptions);
    }

    [Fact]
    public void Given_GarbageLine_When_SentOverPipe_Then_ItIsIgnoredAndListenerKeepsWorking()
    {
        using var guard = CreateGuard();
        var received = new TaskCompletionSource<InstanceCommand>(TaskCreationOptions.RunContinuationsAsynchronously);
        guard.CommandReceived += command => received.TrySetResult(command);
        Assert.True(guard.TryAcquire());

        SendRaw("bogus");

        Waiting.For(_log.WaitForAsync(m => m.Contains("Ignored an unknown instance command: 'bogus'")));
        Assert.False(received.Task.IsCompleted);
        Assert.True(guard.TrySend(InstanceCommand.ShowSettings, Waiting.FailureGuard));
        Assert.Equal(InstanceCommand.ShowSettings, Waiting.For(received.Task));
    }

    [Fact]
    public void Given_ClientClosesWithoutWriting_When_Received_Then_EmptyCommandIsIgnored()
    {
        using var guard = CreateGuard();
        Assert.True(guard.TryAcquire());

        using (var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly))
        {
            client.Connect(Waiting.FailureGuard);
        }

        Waiting.For(_log.WaitForAsync(m => m.Contains("Ignored an unknown instance command: ''")));
    }

    [Fact]
    public void Given_ThrowingHandler_When_CommandReceived_Then_ErrorIsLoggedAndListenerKeepsWorking()
    {
        using var guard = CreateGuard();
        var calls = 0;
        var second = new TaskCompletionSource<InstanceCommand>(TaskCreationOptions.RunContinuationsAsynchronously);
        guard.CommandReceived += command =>
        {
            if (Interlocked.Increment(ref calls) == 1)
            {
                throw new InvalidOperationException("handler failure");
            }

            second.TrySetResult(command);
        };
        Assert.True(guard.TryAcquire());

        Assert.True(guard.TrySend(InstanceCommand.ShowSettings, Waiting.FailureGuard));
        Waiting.For(_log.WaitForAsync(m => m.Contains("A handler of 'ShowSettings' failed.")));
        Assert.True(guard.TrySend(InstanceCommand.ShowSettings, Waiting.FailureGuard));

        Assert.Equal(InstanceCommand.ShowSettings, Waiting.For(second.Task));
        Assert.Contains(_log.Exceptions, e => e.Message == "handler failure");
    }

    [Fact]
    public void Given_PipeNameAlreadyInUse_When_Listening_Then_FailureIsLoggedAndDisposeStopsRetry()
    {
        using var blocker = new NamedPipeServerStream(_pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly);
        var guard = CreateGuard();
        Assert.True(guard.TryAcquire());

        Waiting.For(_log.WaitForAsync(m => m.Contains("Single-instance pipe failed; listening again.")));
        guard.Dispose();

        Assert.NotEmpty(_log.Exceptions);
    }

    [Fact]
    public void Given_PipeNameAlreadyInUse_When_RetryDelayElapses_Then_ListenerTriesAgain()
    {
        using var blocker = new NamedPipeServerStream(_pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.CurrentUserOnly);
        var guard = CreateGuard();
        Assert.True(guard.TryAcquire());

        Waiting.For(_log.WaitForAsync(_ => _log.Messages.Count(m => m.Contains("Single-instance pipe failed")) >= 2));
        guard.Dispose();

        Assert.True(_log.Exceptions.Count >= 2);
    }

    [Fact]
    public void Given_AcquiredGuard_When_Dispose_Then_MutexIsReleasedForNewGuard()
    {
        var first = CreateGuard();
        Assert.True(first.TryAcquire());
        first.Dispose();
        using var second = CreateGuard();

        var acquired = Waiting.OnNewThread(() =>
        {
            var result = second.TryAcquire();
            second.Dispose();
            return result;
        });

        Assert.True(acquired);
    }

    [Fact]
    public void Given_AcquiredGuard_When_DisposeTwice_Then_SecondCallIsNoOp()
    {
        var guard = CreateGuard();
        guard.TryAcquire();
        guard.Dispose();

        var exception = Record.Exception(guard.Dispose);

        Assert.Null(exception);
    }

    [Fact]
    public void Given_NeverAcquiredGuard_When_Dispose_Then_DoesNotThrow()
    {
        var guard = CreateGuard();

        var exception = Record.Exception(guard.Dispose);

        Assert.Null(exception);
    }

    [Fact]
    public void Given_FailedAcquire_When_Dispose_Then_DoesNotThrow()
    {
        using var first = CreateGuard();
        Assert.True(first.TryAcquire());
        var second = CreateGuard();
        Assert.False(Waiting.OnNewThread(second.TryAcquire));

        var exception = Record.Exception(second.Dispose);

        Assert.Null(exception);
    }

    [Fact]
    public void Given_AcquiredOnAnotherThread_When_DisposeOnThisThread_Then_LogsAndStillCleansUp()
    {
        var guard = CreateGuard();
        Assert.True(Waiting.OnNewThread(guard.TryAcquire));

        guard.Dispose();

        Assert.Contains(_log.Messages, m => m.Contains("disposed on a different thread"));
    }

    [Fact]
    public void Given_MutexAbandonedByDeadThread_When_TryAcquire_Then_TakesItOver()
    {
        Mutex? abandoned = null;
        Waiting.OnNewThread(() =>
        {
            abandoned = new Mutex(initiallyOwned: false, _mutexName);
            return abandoned.WaitOne(TimeSpan.Zero);
        });
        using var guard = CreateGuard();

        try
        {
            Assert.True(guard.TryAcquire());
            Assert.Contains(_log.Messages, m => m.Contains("abandoned"));
        }
        finally
        {
            abandoned?.Dispose();
        }
    }

    [Fact]
    public void Given_RealNames_When_CreateDefault_Then_ReturnsUnacquiredGuard()
    {
        using var guard = SingleInstanceGuard.CreateDefault(NullDebugLog.Instance);

        Assert.NotNull(guard);
    }

    private void SendRaw(string line)
    {
        using var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
        client.Connect(Waiting.FailureGuard);
        using var writer = new StreamWriter(client);
        writer.WriteLine(line);
        writer.Flush();
    }
}
