using System.Diagnostics;
using System.IO.Pipes;
using CamMicIndicator.Core.Diagnostics;

namespace CamMicIndicator.Core.Startup;

/// <summary>
/// Keeps a single instance per user session (RNF08): a "Local\" mutex marks the first instance, and a local named
/// pipe, restricted to the current user, lets a second instance send it a command before exiting
/// (analysis, section 8.2.3). The pipe never leaves the machine (RNF03).
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    private readonly string _mutexName;
    private readonly string _pipeName;
    private readonly IDebugLog _log;
    private readonly CancellationTokenSource _stop = new();
    private Mutex? _mutex;
    private int _ownerThreadId;
    private Task? _listener;
    private bool _disposed;

    public SingleInstanceGuard(string mutexName, string pipeName, IDebugLog log)
    {
        _mutexName = mutexName;
        _pipeName = pipeName;
        _log = log;
    }

    /// <summary>Raised on a thread-pool thread when another instance sends a command.</summary>
    public event Action<InstanceCommand>? CommandReceived;

    public static SingleInstanceGuard CreateDefault(IDebugLog log)
    {
        using var process = Process.GetCurrentProcess();
        return new SingleInstanceGuard(
            AppConstants.SingleInstanceMutexName,
            $"{AppConstants.SingleInstancePipePrefix}.{process.SessionId}",
            log);
    }

    /// <summary>
    /// Tries to become the first instance. On success, starts listening for commands and keeps the mutex until
    /// <see cref="Dispose"/>, which must run on the same thread (mutex ownership is per thread).
    /// </summary>
    public bool TryAcquire()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_mutex is not null)
        {
            return true;
        }

        var mutex = new Mutex(initiallyOwned: false, _mutexName);
        bool acquired;
        try
        {
            acquired = mutex.WaitOne(TimeSpan.Zero);
        }
        catch (AbandonedMutexException)
        {
            // The previous owner died without releasing it: the mutex is now ours.
            _log.Write("Single-instance mutex was abandoned by a previous instance; taking it over.");
            acquired = true;
        }

        if (!acquired)
        {
            mutex.Dispose();
            return false;
        }

        _mutex = mutex;
        _ownerThreadId = Environment.CurrentManagedThreadId;
        _listener = Task.Run(() => ListenAsync(_stop.Token));
        return true;
    }

    /// <summary>Sends a command to the first instance. Returns false if it could not be delivered in time.</summary>
    public bool TrySend(InstanceCommand command, TimeSpan timeout)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(timeout);
            using var writer = new StreamWriter(client);
            writer.WriteLine(InstanceCommandText.ToText(command));
            writer.Flush();
            return true;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            _log.Write($"Could not send '{command}' to the running instance.", ex);
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stop.Cancel();
        WaitForListener();
        ReleaseMutex();
        _stop.Dispose();
    }

    private async Task ListenAsync(CancellationToken cancel)
    {
        while (!cancel.IsCancellationRequested)
        {
            try
            {
                await ReceiveOneAsync(cancel);
            }
            catch (OperationCanceledException) when (cancel.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _log.Write("Single-instance pipe failed; listening again.", ex);
                await DelayBeforeRetryAsync(cancel);
            }
        }
    }

    private async Task ReceiveOneAsync(CancellationToken cancel)
    {
        await using var server = new NamedPipeServerStream(
            _pipeName,
            PipeDirection.In,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

        await server.WaitForConnectionAsync(cancel);
        using var reader = new StreamReader(server);
        var text = await reader.ReadLineAsync(cancel);

        if (!InstanceCommandText.TryParse(text, out var command))
        {
            _log.Write($"Ignored an unknown instance command: '{text}'.");
            return;
        }

        _log.Write($"Received '{command}' from another instance.");
        Raise(command);
    }

    private void Raise(InstanceCommand command)
    {
        try
        {
            CommandReceived?.Invoke(command);
        }
        catch (Exception ex)
        {
            // A failing subscriber must not stop the listener; the error is logged and listening goes on.
            _log.Write($"A handler of '{command}' failed.", ex);
        }
    }

    private static async Task DelayBeforeRetryAsync(CancellationToken cancel)
    {
        try
        {
            await Task.Delay(RetryDelay, cancel);
        }
        catch (OperationCanceledException)
        {
            // Stopping: the loop condition ends the listener.
        }
    }

    private void WaitForListener()
    {
        try
        {
            _listener?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException ex)
        {
            _log.Write("Single-instance listener ended with an error.", ex);
        }
    }

    private void ReleaseMutex()
    {
        if (_mutex is null)
        {
            return;
        }

        if (Environment.CurrentManagedThreadId == _ownerThreadId)
        {
            _mutex.ReleaseMutex();
        }
        else
        {
            // Only the owner thread can release it; closing the handle still frees it when the process ends.
            _log.Write("Single-instance mutex disposed on a different thread than the one that acquired it.");
        }

        _mutex.Dispose();
        _mutex = null;
    }
}
