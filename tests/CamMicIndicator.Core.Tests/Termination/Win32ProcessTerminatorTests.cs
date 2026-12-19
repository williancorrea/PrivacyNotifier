using System.Diagnostics;
using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Termination;

namespace CamMicIndicator.Core.Tests.Termination;

/// <summary>Integration tests (E10): the only ones that end a real process, a harmless child started by the test.</summary>
public sealed class Win32ProcessTerminatorTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    private static Process StartChild()
    {
        var info = new ProcessStartInfo("cmd.exe", "/c ping -n 30 127.0.0.1 > nul")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
        };
        return Process.Start(info)!;
    }

    private static void Cleanup(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
        }
        finally
        {
            process.Dispose();
        }
    }

    [Fact]
    public void Given_RunningChildWithMatchingStartTime_When_Terminate_Then_ProcessEnds()
    {
        var process = StartChild();
        try
        {
            var result = new Win32ProcessTerminator().Terminate(process.Id, process.StartTime.ToUniversalTime(), Wait);

            Assert.Equal(TerminateOutcome.Terminated, result.Outcome);
            Assert.True(process.WaitForExit(5000), "The child process should have ended.");
            Assert.True(process.HasExited);
        }
        finally
        {
            Cleanup(process);
        }
    }

    [Fact]
    public void Given_WrongStartTime_When_Terminate_Then_NotRunningAndProcessKeepsRunning()
    {
        var process = StartChild();
        try
        {
            var result = new Win32ProcessTerminator().Terminate(
                process.Id,
                process.StartTime.ToUniversalTime().AddSeconds(1),
                Wait);

            Assert.Equal(TerminateOutcome.NotRunning, result.Outcome);
            Assert.False(process.HasExited, "A process with another start time must not be ended.");
        }
        finally
        {
            Cleanup(process);
        }
    }

    [Fact]
    public void Given_ExitedProcess_When_Terminate_Then_NotRunning()
    {
        var process = StartChild();
        int pid;
        DateTime start;
        try
        {
            pid = process.Id;
            start = process.StartTime.ToUniversalTime();
            process.Kill(entireProcessTree: true);
            Assert.True(process.WaitForExit(5000), "The child process should have ended.");
        }
        finally
        {
            Cleanup(process);
        }

        var result = new Win32ProcessTerminator().Terminate(pid, start, Wait);

        Assert.Equal(TerminateOutcome.NotRunning, result.Outcome);
    }
}
