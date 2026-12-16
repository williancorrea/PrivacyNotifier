using System.Diagnostics.CodeAnalysis;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Startup;
using Windows.ApplicationModel;

namespace CamMicIndicator.Core.Platform;

/// <summary>
/// <see cref="IStartupTask"/> over the WinRT <see cref="StartupTask"/> of the package (ATV-29). Works only in the MSIX
/// package: the task id must match the <c>desktop:StartupTask</c> of the manifest.
/// </summary>
/// <remarks>
/// The WinRT calls are asynchronous; they run on the thread pool and are awaited synchronously, so the UI thread never
/// waits for a completion that needs itself. A packaged desktop app gets no consent dialog from
/// <see cref="StartupTask.RequestEnableAsync"/>.
/// </remarks>
/// <param name="taskId">The <c>TaskId</c> of the manifest (<see cref="AppConstants.StartupTaskId"/>).</param>
/// <param name="log">Debug log.</param>
[ExcludeFromCodeCoverage(Justification = "Thin wrapper over the WinRT StartupTask; the rules are in PackagedStartupService.")]
public sealed class WindowsStartupTask(string taskId, IDebugLog log) : IStartupTask
{
    public StartupTaskStatus GetState() =>
        Run("read the startup task", task => Task.FromResult(task.State), StartupTaskStatus.Disabled);

    public StartupTaskStatus RequestEnable() =>
        Run("enable the startup task", async task => await task.RequestEnableAsync(), StartupTaskStatus.Disabled);

    public bool Disable() =>
        Run(
            "disable the startup task",
            task =>
            {
                task.Disable();
                return Task.FromResult(StartupTaskState.Disabled);
            },
            StartupTaskStatus.Enabled) != StartupTaskStatus.Enabled;

    private StartupTaskStatus Run(
        string action,
        Func<StartupTask, Task<StartupTaskState>> call,
        StartupTaskStatus onFailure)
    {
        try
        {
            var state = Task.Run(async () => await call(await StartupTask.GetAsync(taskId))).GetAwaiter().GetResult();
            return (StartupTaskStatus)(int)state;
        }
        catch (Exception exception)
        {
            log.Write($"Could not {action} '{taskId}'.", exception);
            return onFailure;
        }
    }
}
