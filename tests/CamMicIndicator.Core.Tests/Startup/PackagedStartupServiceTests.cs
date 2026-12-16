using CamMicIndicator.Core.Startup;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Startup;

public sealed class PackagedStartupServiceTests
{
    private readonly FakeStartupTask _task = new();
    private readonly RecordingDebugLog _log = new();

    private PackagedStartupService Create() => new(_task, _log);

    [Fact]
    public void Given_NullTask_When_Constructed_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new PackagedStartupService(null!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Constructed_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new PackagedStartupService(_task, null!));
    }

    [Theory]
    [InlineData(StartupTaskStatus.Disabled, false)]
    [InlineData(StartupTaskStatus.DisabledByUser, true)]
    [InlineData(StartupTaskStatus.Enabled, true)]
    [InlineData(StartupTaskStatus.DisabledByPolicy, true)]
    [InlineData(StartupTaskStatus.EnabledByPolicy, true)]
    public void Given_TaskState_When_IsRegistered_Then_TrueUnlessDisabled(StartupTaskStatus state, bool expected)
    {
        _task.State = state;

        Assert.Equal(expected, Create().IsRegistered());
    }

    [Theory]
    [InlineData(StartupTaskStatus.Disabled, false)]
    [InlineData(StartupTaskStatus.DisabledByUser, true)]
    [InlineData(StartupTaskStatus.Enabled, false)]
    [InlineData(StartupTaskStatus.DisabledByPolicy, true)]
    [InlineData(StartupTaskStatus.EnabledByPolicy, false)]
    public void Given_TaskState_When_IsDisabledByWindows_Then_TrueForUserOrPolicyDisable(StartupTaskStatus state, bool expected)
    {
        _task.State = state;

        Assert.Equal(expected, Create().IsDisabledByWindows());
    }

    [Theory]
    [InlineData(StartupTaskStatus.Disabled, StartupState.Disabled)]
    [InlineData(StartupTaskStatus.DisabledByUser, StartupState.DisabledByWindows)]
    [InlineData(StartupTaskStatus.Enabled, StartupState.Enabled)]
    [InlineData(StartupTaskStatus.DisabledByPolicy, StartupState.DisabledByWindows)]
    [InlineData(StartupTaskStatus.EnabledByPolicy, StartupState.Enabled)]
    public void Given_TaskState_When_GetEffectiveState_Then_MapsToStartupState(StartupTaskStatus state, StartupState expected)
    {
        _task.State = state;

        Assert.Equal(expected, Create().GetEffectiveState());
        Assert.Equal(expected, PackagedStartupService.ToStartupState(state));
    }

    [Fact]
    public void Given_UnknownTaskState_When_ToStartupState_Then_ReturnsDisabled()
    {
        Assert.Equal(StartupState.Disabled, PackagedStartupService.ToStartupState((StartupTaskStatus)99));
    }

    [Theory]
    [InlineData(StartupTaskStatus.Enabled, true)]
    [InlineData(StartupTaskStatus.EnabledByPolicy, true)]
    [InlineData(StartupTaskStatus.Disabled, false)]
    [InlineData(StartupTaskStatus.DisabledByUser, false)]
    [InlineData(StartupTaskStatus.DisabledByPolicy, false)]
    public void Given_RequestResult_When_Enable_Then_ReturnsWhetherEnabledAndLogs(StartupTaskStatus result, bool expected)
    {
        _task.RequestEnableResult = result;

        Assert.Equal(expected, Create().Enable());

        Assert.Equal(1, _task.RequestEnableCalls);
        Assert.Contains(_log.Messages, m => m.Contains(result.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public void Given_DisableCallFails_When_Disable_Then_ReturnsFalseWithoutReadingState()
    {
        _task.DisableResult = false;

        Assert.False(Create().Disable());

        Assert.Equal(1, _task.DisableCalls);
        Assert.Equal(0, _task.GetStateCalls);
        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_DisableSucceedsAndTaskIsDisabled_When_Disable_Then_ReturnsTrueAndLogs()
    {
        _task.State = StartupTaskStatus.Enabled;

        Assert.True(Create().Disable());

        Assert.Single(_log.Messages, m => m.Contains("Disabled", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_DisableSucceedsButTaskStaysEnabled_When_Disable_Then_ReturnsFalse()
    {
        _task.State = StartupTaskStatus.EnabledByPolicy;
        _task.DisableChangesState = false;

        Assert.False(Create().Disable());
    }

    [Theory]
    [InlineData(true, StartupTaskStatus.Disabled, 1, 0)]
    [InlineData(true, StartupTaskStatus.DisabledByUser, 0, 0)]
    [InlineData(true, StartupTaskStatus.Enabled, 0, 0)]
    [InlineData(true, StartupTaskStatus.DisabledByPolicy, 0, 0)]
    [InlineData(true, StartupTaskStatus.EnabledByPolicy, 0, 0)]
    [InlineData(false, StartupTaskStatus.Disabled, 0, 0)]
    [InlineData(false, StartupTaskStatus.DisabledByUser, 0, 0)]
    [InlineData(false, StartupTaskStatus.Enabled, 0, 1)]
    [InlineData(false, StartupTaskStatus.DisabledByPolicy, 0, 0)]
    [InlineData(false, StartupTaskStatus.EnabledByPolicy, 0, 0)]
    public void Given_PreferenceAndState_When_Reconcile_Then_CallsOnlyWhatIsNeeded(
        bool preference, StartupTaskStatus state, int expectedEnableCalls, int expectedDisableCalls)
    {
        _task.State = state;

        Create().Reconcile(preference);

        Assert.Equal(expectedEnableCalls, _task.RequestEnableCalls);
        Assert.Equal(expectedDisableCalls, _task.DisableCalls);
    }

    [Theory]
    [InlineData(true, StartupTaskStatus.Disabled, "enabling it")]
    [InlineData(true, StartupTaskStatus.DisabledByUser, "leaving it disabled")]
    [InlineData(true, StartupTaskStatus.DisabledByPolicy, "leaving it disabled")]
    [InlineData(false, StartupTaskStatus.Enabled, "disabling it")]
    [InlineData(false, StartupTaskStatus.EnabledByPolicy, "cannot disable it")]
    public void Given_PreferenceAndState_When_Reconcile_Then_LogsTheDecision(
        bool preference, StartupTaskStatus state, string expectedText)
    {
        _task.State = state;

        Create().Reconcile(preference);

        Assert.Contains(_log.Messages, m => m.Contains(expectedText, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true, StartupTaskStatus.Enabled)]
    [InlineData(true, StartupTaskStatus.EnabledByPolicy)]
    [InlineData(false, StartupTaskStatus.Disabled)]
    [InlineData(false, StartupTaskStatus.DisabledByUser)]
    [InlineData(false, StartupTaskStatus.DisabledByPolicy)]
    public void Given_StateAlreadyMatches_When_Reconcile_Then_LogsNothing(bool preference, StartupTaskStatus state)
    {
        _task.State = state;

        Create().Reconcile(preference);

        Assert.Empty(_log.Messages);
    }
}
