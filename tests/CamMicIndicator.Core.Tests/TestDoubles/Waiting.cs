namespace CamMicIndicator.Core.Tests.TestDoubles;

/// <summary>Blocking helpers kept out of the test methods; the timeout is only a failure guard.</summary>
internal static class Waiting
{
    public static readonly TimeSpan FailureGuard = TimeSpan.FromSeconds(5);

    public static void For(Task task)
    {
        Assert.True(task.Wait(FailureGuard), "The awaited event did not happen in time.");
    }

    public static T For<T>(Task<T> task)
    {
        Assert.True(task.Wait(FailureGuard), "The awaited event did not happen in time.");
        return task.Result;
    }

    /// <summary>Runs the function on a dedicated thread that ends right after it (mutex ownership is per thread).</summary>
    public static T OnNewThread<T>(Func<T> function)
    {
        T result = default!;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = function();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.Start();
        Assert.True(thread.Join(FailureGuard), "The helper thread did not finish in time.");
        if (error is not null)
        {
            throw new InvalidOperationException("The helper thread failed.", error);
        }

        return result;
    }
}
