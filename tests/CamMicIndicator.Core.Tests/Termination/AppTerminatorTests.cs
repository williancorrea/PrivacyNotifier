using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Termination;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Termination;

public sealed class AppTerminatorTests
{
    private const string AppId = @"c:\apps\teams.exe";
    private const string AppPath = @"C:\Apps\Teams.exe";
    private const string SystemDirectory = @"C:\Windows\System32";
    private static readonly DateTime Since = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ProcessStart = Since.AddMinutes(-30);

    private readonly FakeProcessInspector _inspector = new();
    private readonly FakeTerminator _terminator = new();
    private readonly FakeConfirmation _confirmation = new();
    private readonly RecordingDebugLog _log = new();
    private readonly TimeSpan _wait = TimeSpan.FromSeconds(3);

    private AppTerminator NewTerminator() =>
        new(_inspector, _terminator, new AppTerminationGuard(500, SystemDirectory), _confirmation, _log, _wait);

    private static DeviceUsage Usage(DeviceKind kind, int? pid, string appId = AppId, DateTime? since = null) =>
        new(kind, appId, "Teams", since ?? Since, "source", pid);

    private void Running(int pid, string path = AppPath, DateTime? start = null) =>
        _inspector.SetRunning(pid, path, start ?? ProcessStart);

    // ---- construction ----

    [Fact]
    public void Given_NullArguments_When_Constructed_Then_Throw()
    {
        var guard = new AppTerminationGuard(1, SystemDirectory);

        Assert.Throws<ArgumentNullException>(() => new AppTerminator(null!, _terminator, guard, _confirmation, _log, _wait));
        Assert.Throws<ArgumentNullException>(() => new AppTerminator(_inspector, null!, guard, _confirmation, _log, _wait));
        Assert.Throws<ArgumentNullException>(() => new AppTerminator(_inspector, _terminator, null!, _confirmation, _log, _wait));
        Assert.Throws<ArgumentNullException>(() => new AppTerminator(_inspector, _terminator, guard, null!, _log, _wait));
        Assert.Throws<ArgumentNullException>(() => new AppTerminator(_inspector, _terminator, guard, _confirmation, null!, _wait));
    }

    [Fact]
    public void Given_NegativeWait_When_Constructed_Then_ThrowsArgumentOutOfRangeException()
    {
        var guard = new AppTerminationGuard(1, SystemDirectory);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new AppTerminator(_inspector, _terminator, guard, _confirmation, _log, TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void Given_ZeroWait_When_Constructed_Then_DoesNotThrow()
    {
        var guard = new AppTerminationGuard(1, SystemDirectory);

        var exception = Record.Exception(
            () => new AppTerminator(_inspector, _terminator, guard, _confirmation, _log, TimeSpan.Zero));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_DefaultWait_When_Read_Then_IsTwoSeconds()
    {
        Assert.Equal(TimeSpan.FromSeconds(2), AppTerminator.DefaultWait);
    }

    // ---- CanTerminate ----

    [Theory]
    [InlineData("", false)]
    [InlineData("pid:12", false)]
    [InlineData(AppId, true)]
    public void Given_AppId_When_CanTerminate_Then_ExcludesEmptyAndProtected(string appId, bool expected)
    {
        Assert.Equal(expected, AppTerminator.CanTerminate(appId));
    }

    [Fact]
    public void Given_NullAppId_When_CanTerminate_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => AppTerminator.CanTerminate(null!));
    }

    // ---- arguments ----

    [Fact]
    public async Task Given_NullArguments_When_TerminateAsync_Then_Throw()
    {
        var terminator = NewTerminator();

        await Assert.ThrowsAsync<ArgumentNullException>(() => terminator.TerminateAsync(null!, "Teams", []));
        await Assert.ThrowsAsync<ArgumentNullException>(() => terminator.TerminateAsync(AppId, null!, []));
        await Assert.ThrowsAsync<ArgumentNullException>(() => terminator.TerminateAsync(AppId, "Teams", null!));
    }

    // ---- before asking ----

    [Fact]
    public async Task Given_ProtectedAppId_When_TerminateAsync_Then_RefusedWithoutAsking()
    {
        var report = await NewTerminator().TerminateAsync("pid:12", "Unknown", [Usage(DeviceKind.Camera, 12, "pid:12")]);

        Assert.Equal(TerminateOutcome.Refused, report.Outcome);
        Assert.Equal("Unknown", report.DisplayName);
        Assert.Empty(report.Processes);
        Assert.Empty(_confirmation.Calls);
        Assert.Empty(_terminator.Calls);
    }

    [Fact]
    public async Task Given_EmptyAppId_When_TerminateAsync_Then_RefusedWithoutAsking()
    {
        var report = await NewTerminator().TerminateAsync("", "Nothing", []);

        Assert.Equal(TerminateOutcome.Refused, report.Outcome);
        Assert.Empty(_confirmation.Calls);
    }

    [Fact]
    public async Task Given_OnlyOtherApps_When_TerminateAsync_Then_NotRunningWithoutAsking()
    {
        var active = new[] { Usage(DeviceKind.Camera, 20, @"c:\apps\other.exe") };

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", active);

        Assert.Equal(TerminateOutcome.NotRunning, report.Outcome);
        Assert.Empty(report.Processes);
        Assert.Empty(_confirmation.Calls);
        Assert.Empty(_terminator.Calls);
    }

    [Fact]
    public async Task Given_UsagesWithoutProcessId_When_TerminateAsync_Then_NotRunningWithoutAsking()
    {
        var active = new[] { Usage(DeviceKind.Camera, null) };

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", active);

        Assert.Equal(TerminateOutcome.NotRunning, report.Outcome);
        Assert.Empty(_confirmation.Calls);
    }

    // ---- confirmation ----

    [Fact]
    public async Task Given_TwoPidsUnsorted_When_TerminateAsync_Then_ConfirmationGetsNameAndDistinctSortedPids()
    {
        Running(30);
        Running(10);
        var active = new[]
        {
            Usage(DeviceKind.Camera, 30),
            Usage(DeviceKind.Microphone, 10),
            Usage(DeviceKind.Microphone, 30),
        };

        await NewTerminator().TerminateAsync(AppId, "Teams", active);

        var call = Assert.Single(_confirmation.Calls);
        Assert.Equal("Teams", call.DisplayName);
        Assert.Equal([10, 30], call.ProcessIds);
        Assert.False(call.IsBrowser);
    }

    [Fact]
    public async Task Given_KnownBrowser_When_TerminateAsync_Then_ConfirmationFlagsBrowser()
    {
        const string browserId = @"c:\program files\google\chrome\application\chrome.exe";
        Running(10, @"C:\Program Files\Google\Chrome\Application\chrome.exe");

        await NewTerminator().TerminateAsync(browserId, "Chrome", [Usage(DeviceKind.Camera, 10, browserId)]);

        Assert.True(Assert.Single(_confirmation.Calls).IsBrowser);
    }

    [Fact]
    public async Task Given_AppIdWithOtherCase_When_TerminateAsync_Then_UsagesAreMatchedIgnoringCase()
    {
        Running(10);
        var active = new[] { Usage(DeviceKind.Camera, 10, @"C:\Apps\TEAMS.exe") };

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", active);

        Assert.Equal(TerminateOutcome.Terminated, report.Outcome);
        Assert.Equal([10], _confirmation.Calls[0].ProcessIds);
    }

    [Fact]
    public async Task Given_UserSaysNo_When_TerminateAsync_Then_CancelledAndNothingEnded()
    {
        Running(10);
        _confirmation.Answer = false;

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Equal(TerminateOutcome.Cancelled, report.Outcome);
        Assert.Empty(report.Processes);
        Assert.Empty(_terminator.Calls);
        Assert.Equal(0, _inspector.InspectCount);
    }

    // ---- ending ----

    [Fact]
    public async Task Given_CameraAndMicrophoneOfSamePid_When_TerminateAsync_Then_EndsTheProcessOnce()
    {
        Running(10);
        var active = new[] { Usage(DeviceKind.Camera, 10), Usage(DeviceKind.Microphone, 10) };

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", active);

        Assert.Single(_terminator.Calls);
        Assert.Equal(TerminateOutcome.Terminated, report.Outcome);
        Assert.Equal(TerminateOutcome.Terminated, Assert.Single(report.Processes).Value.Outcome);
    }

    [Fact]
    public async Task Given_TwoPids_When_TerminateAsync_Then_EndsEachOne()
    {
        Running(10);
        Running(20);
        var active = new[] { Usage(DeviceKind.Camera, 20), Usage(DeviceKind.Microphone, 10) };

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", active);

        Assert.Equal([10, 20], _terminator.Calls.Select(c => c.ProcessId).Order());
        Assert.Equal(2, report.Processes.Count);
    }

    [Fact]
    public async Task Given_RunningProcess_When_TerminateAsync_Then_PassesInspectedStartTimeAndConfiguredWait()
    {
        Running(10);

        await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        var call = Assert.Single(_terminator.Calls);
        Assert.Equal(10, call.ProcessId);
        Assert.Equal(ProcessStart, call.StartTimeUtc);
        Assert.Equal(_wait, call.Wait);
    }

    [Fact]
    public async Task Given_ProcessNotRunning_When_TerminateAsync_Then_NotRunningAndNoCall()
    {
        var report = await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Equal(TerminateOutcome.NotRunning, report.Outcome);
        Assert.Empty(_terminator.Calls);
    }

    [Fact]
    public async Task Given_AccessDenied_When_TerminateAsync_Then_AccessDeniedAndNoCall()
    {
        _inspector.SetAccessDenied(10);

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Equal(TerminateOutcome.AccessDenied, report.Outcome);
        Assert.Empty(_terminator.Calls);
    }

    [Fact]
    public async Task Given_CriticalSystemProcess_When_TerminateAsync_Then_RefusedAndNoCall()
    {
        const string svchost = @"c:\windows\system32\svchost.exe";
        Running(10, @"C:\Windows\System32\svchost.exe");

        var report = await NewTerminator().TerminateAsync(svchost, "Host", [Usage(DeviceKind.Microphone, 10, svchost)]);

        Assert.Equal(TerminateOutcome.Refused, report.Outcome);
        Assert.Empty(_terminator.Calls);
    }

    [Fact]
    public async Task Given_PidNowRunsAnotherExecutable_When_TerminateAsync_Then_NotRunningAndNoCall()
    {
        Running(10, @"C:\Apps\Other.exe");

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Equal(TerminateOutcome.NotRunning, report.Outcome);
        Assert.Empty(_terminator.Calls);
    }

    [Fact]
    public async Task Given_ProcessStartedAfterUsageSeen_When_TerminateAsync_Then_NotRunningAndNoCall()
    {
        Running(10, start: Since.AddSeconds(1));

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Equal(TerminateOutcome.NotRunning, report.Outcome);
        Assert.Empty(_terminator.Calls);
    }

    [Fact]
    public async Task Given_ProcessStartedExactlyAtUsageStart_When_TerminateAsync_Then_Ends()
    {
        Running(10, start: Since);

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Equal(TerminateOutcome.Terminated, report.Outcome);
        Assert.Single(_terminator.Calls);
    }

    [Fact]
    public async Task Given_UsagesOfSamePidSeenAtDifferentTimes_When_TerminateAsync_Then_EarliestIsUsed()
    {
        // Started after the earliest usage but before the latest one: a reused PID must be rejected.
        Running(10, start: Since.AddMinutes(1));
        var active = new[]
        {
            Usage(DeviceKind.Camera, 10, since: Since.AddMinutes(5)),
            Usage(DeviceKind.Microphone, 10, since: Since),
        };

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", active);

        Assert.Equal(TerminateOutcome.NotRunning, report.Outcome);
        Assert.Empty(_terminator.Calls);
    }

    [Theory]
    [InlineData(TerminateOutcome.Terminated, 0)]
    [InlineData(TerminateOutcome.Requested, 0)]
    [InlineData(TerminateOutcome.AccessDenied, 5)]
    [InlineData(TerminateOutcome.Failed, 1816)]
    [InlineData(TerminateOutcome.NotRunning, 0)]
    [InlineData(TerminateOutcome.Refused, 0)]
    public async Task Given_TerminatorResult_When_TerminateAsync_Then_PassesItThrough(TerminateOutcome outcome, int win32Error)
    {
        Running(10);
        _terminator.Results[10] = new TerminateResult(outcome, win32Error);

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Equal(outcome, report.Outcome);
        Assert.Equal(new TerminateResult(outcome, win32Error), report.Processes[10]);
    }

    public static TheoryData<TerminateOutcome, TerminateOutcome, TerminateOutcome> MixedOutcomes()
    {
        TerminateOutcome[] order =
        [
            TerminateOutcome.Failed,
            TerminateOutcome.AccessDenied,
            TerminateOutcome.Refused,
            TerminateOutcome.Requested,
            TerminateOutcome.Terminated,
            TerminateOutcome.NotRunning,
        ];
        var data = new TheoryData<TerminateOutcome, TerminateOutcome, TerminateOutcome>();
        for (var i = 0; i < order.Length; i++)
        {
            for (var j = 0; j < order.Length; j++)
            {
                data.Add(order[i], order[j], order[Math.Min(i, j)]);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(MixedOutcomes))]
    public async Task Given_TwoProcessesWithDifferentResults_When_TerminateAsync_Then_ReportsTheMostImportant(
        TerminateOutcome first,
        TerminateOutcome second,
        TerminateOutcome expected)
    {
        Running(10);
        Running(20);
        _terminator.Results[10] = new TerminateResult(first);
        _terminator.Results[20] = new TerminateResult(second);
        var active = new[] { Usage(DeviceKind.Camera, 10), Usage(DeviceKind.Camera, 20) };

        var report = await NewTerminator().TerminateAsync(AppId, "Teams", active);

        Assert.Equal(expected, report.Outcome);
        Assert.Equal(first, report.Processes[10].Outcome);
        Assert.Equal(second, report.Processes[20].Outcome);
    }

    // ---- log ----

    [Fact]
    public async Task Given_FailedProcess_When_TerminateAsync_Then_LogsPidOutcomeAndError()
    {
        Running(10);
        _terminator.Results[10] = new TerminateResult(TerminateOutcome.Failed, 1816);

        await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Contains(_log.Messages, m => m.Contains("pid 10", StringComparison.Ordinal)
            && m.Contains("Failed", StringComparison.Ordinal)
            && m.Contains("1816", StringComparison.Ordinal));
        Assert.Contains(_log.Messages, m => m.Contains(AppId, StringComparison.Ordinal)
            && m.EndsWith("Failed.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Given_UserSaysNo_When_TerminateAsync_Then_LogsCancellation()
    {
        Running(10);
        _confirmation.Answer = false;

        await NewTerminator().TerminateAsync(AppId, "Teams", [Usage(DeviceKind.Camera, 10)]);

        Assert.Contains(_log.Messages, m => m.Contains("cancelled", StringComparison.Ordinal));
    }

    private sealed class FakeTerminator : IProcessTerminator
    {
        private readonly List<(int ProcessId, DateTime StartTimeUtc, TimeSpan Wait)> _calls = [];

        public Dictionary<int, TerminateResult> Results { get; } = [];

        public IReadOnlyList<(int ProcessId, DateTime StartTimeUtc, TimeSpan Wait)> Calls
        {
            get
            {
                lock (_calls)
                {
                    return [.. _calls];
                }
            }
        }

        public TerminateResult Terminate(int processId, DateTime startTimeUtc, TimeSpan wait)
        {
            lock (_calls)
            {
                _calls.Add((processId, startTimeUtc, wait));
            }

            return Results.GetValueOrDefault(processId, new TerminateResult(TerminateOutcome.Terminated));
        }
    }

    private sealed class FakeConfirmation : IAppTerminationConfirmation
    {
        public bool Answer { get; set; } = true;

        public List<(string DisplayName, IReadOnlyList<int> ProcessIds, bool IsBrowser)> Calls { get; } = [];

        public bool ConfirmTerminate(string displayName, IReadOnlyList<int> processIds, bool isBrowser)
        {
            Calls.Add((displayName, processIds, isBrowser));
            return Answer;
        }
    }
}
