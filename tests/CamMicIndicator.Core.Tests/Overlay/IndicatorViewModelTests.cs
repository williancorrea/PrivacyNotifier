using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Overlay;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Overlay;

public sealed class IndicatorViewModelTests
{
    private static readonly DateTime Since = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static DeviceUsage Usage(DeviceKind kind, string appId) =>
        new(kind, appId, appId, Since, "Test", 1);

    private static UsageStateChangedEventArgs Change(
        UsageState current,
        IReadOnlyList<DeviceUsage> active,
        IReadOnlyList<DeviceUsage>? started = null,
        bool isInitial = false) =>
        new(UsageState.Idle, current, active, started ?? [], [], isInitial);

    private static List<string?> TrackChanges(IndicatorViewModel viewModel)
    {
        var names = new List<string?>();
        viewModel.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void Given_NewViewModel_When_Created_Then_HasInitialValues()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);

        Assert.Equal(UsageState.Idle, viewModel.State);
        Assert.Empty(viewModel.ActiveApps);
        Assert.Equal(0, viewModel.AppCount);
        Assert.False(viewModel.IsPaused);
        Assert.False(viewModel.ShowsCamera);
        Assert.False(viewModel.ShowsMicrophone);
        Assert.False(viewModel.ShowsAppCount);
        Assert.False(viewModel.IsVisible);
    }

    [Fact]
    public void Given_NullChange_When_Apply_Then_ThrowsArgumentNullException()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);

        Assert.Throws<ArgumentNullException>(() => viewModel.Apply(null!));
    }

    [Theory]
    [InlineData(UsageState.Microphone, false, true, true)]
    [InlineData(UsageState.Camera, true, false, true)]
    [InlineData(UsageState.Both, true, true, true)]
    [InlineData(UsageState.Idle, false, false, false)]
    public void Given_State_When_Apply_Then_ExposesSymbolsAndVisibility(
        UsageState state,
        bool camera,
        bool microphone,
        bool visible)
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);

        viewModel.Apply(Change(state, []));

        Assert.Equal(state, viewModel.State);
        Assert.Equal(camera, viewModel.ShowsCamera);
        Assert.Equal(microphone, viewModel.ShowsMicrophone);
        Assert.Equal(visible, viewModel.IsVisible);
    }

    [Fact]
    public void Given_TwoAppsOnMicrophone_When_Apply_Then_AppCountIsTwo()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        IReadOnlyList<DeviceUsage> active =
            [Usage(DeviceKind.Microphone, "a.exe"), Usage(DeviceKind.Microphone, "b.exe")];

        viewModel.Apply(Change(UsageState.Microphone, active));

        Assert.Equal(2, viewModel.AppCount);
        Assert.True(viewModel.ShowsAppCount);
    }

    [Fact]
    public void Given_SameAppOnCameraAndMicrophone_When_Apply_Then_AppCountIsOne()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        IReadOnlyList<DeviceUsage> active =
            [Usage(DeviceKind.Camera, "a.exe"), Usage(DeviceKind.Microphone, "a.exe")];

        viewModel.Apply(Change(UsageState.Both, active));

        Assert.Equal(1, viewModel.AppCount);
        Assert.False(viewModel.ShowsAppCount);
    }

    [Fact]
    public void Given_AppIdsDifferingByCase_When_Apply_Then_CountsThemSeparately()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        IReadOnlyList<DeviceUsage> active =
            [Usage(DeviceKind.Camera, "App.exe"), Usage(DeviceKind.Camera, "app.exe")];

        viewModel.Apply(Change(UsageState.Camera, active));

        Assert.Equal(2, viewModel.AppCount);
    }

    [Fact]
    public void Given_NoApps_When_Apply_Then_AppCountIsZeroAndCounterHidden()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);

        viewModel.Apply(Change(UsageState.Idle, []));

        Assert.Equal(0, viewModel.AppCount);
        Assert.False(viewModel.ShowsAppCount);
    }

    [Fact]
    public void Given_Change_When_Apply_Then_ActiveAppsIsTheEventList()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        IReadOnlyList<DeviceUsage> active = [Usage(DeviceKind.Camera, "a.exe")];

        viewModel.Apply(Change(UsageState.Camera, active));

        Assert.Same(active, viewModel.ActiveApps);
    }

    [Fact]
    public void Given_StateAndCountChange_When_Apply_Then_RaisesDependentPropertyChanges()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        var names = TrackChanges(viewModel);
        IReadOnlyList<DeviceUsage> active =
            [Usage(DeviceKind.Camera, "a.exe"), Usage(DeviceKind.Microphone, "b.exe")];

        viewModel.Apply(Change(UsageState.Both, active));

        Assert.Contains(nameof(IndicatorViewModel.ActiveApps), names);
        Assert.Contains(nameof(IndicatorViewModel.State), names);
        Assert.Contains(nameof(IndicatorViewModel.ShowsCamera), names);
        Assert.Contains(nameof(IndicatorViewModel.ShowsMicrophone), names);
        Assert.Contains(nameof(IndicatorViewModel.IsVisible), names);
        Assert.Contains(nameof(IndicatorViewModel.AppCount), names);
        Assert.Contains(nameof(IndicatorViewModel.ShowsAppCount), names);
    }

    [Fact]
    public void Given_SameStateAndCount_When_ApplyAgain_Then_DoesNotRaiseStateOrCountChanges()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        IReadOnlyList<DeviceUsage> active = [Usage(DeviceKind.Camera, "a.exe")];
        viewModel.Apply(Change(UsageState.Camera, active));
        var names = TrackChanges(viewModel);

        viewModel.Apply(Change(UsageState.Camera, active));

        Assert.Empty(names);
    }

    [Fact]
    public void Given_PausedFalse_When_SetTrue_Then_RaisesPropertyChangedOnce()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        var names = TrackChanges(viewModel);

        viewModel.IsPaused = true;

        Assert.True(viewModel.IsPaused);
        Assert.Equal([nameof(IndicatorViewModel.IsPaused)], names);
    }

    [Fact]
    public void Given_PausedTrue_When_SetTrueAgain_Then_DoesNotRaisePropertyChanged()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System) { IsPaused = true };
        var names = TrackChanges(viewModel);

        viewModel.IsPaused = true;

        Assert.Empty(names);
    }

    [Fact]
    public void Given_StartedUsageAndVisibleState_When_Apply_Then_RaisesPulseRequested()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        var usage = Usage(DeviceKind.Camera, "a.exe");
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Camera, [usage], [usage]));

        Assert.Equal(1, pulses);
    }

    [Fact]
    public void Given_InitialEventWithStartedUsage_When_Apply_Then_RaisesPulseRequested()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        var usage = Usage(DeviceKind.Microphone, "a.exe");
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Microphone, [usage], [usage], isInitial: true));

        Assert.Equal(1, pulses);
    }

    [Fact]
    public void Given_NoStartedUsage_When_Apply_Then_DoesNotRaisePulseRequested()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        var usage = Usage(DeviceKind.Camera, "a.exe");
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Camera, [usage]));

        Assert.Equal(0, pulses);
    }

    [Fact]
    public void Given_StartedUsageButIdleState_When_Apply_Then_DoesNotRaisePulseRequested()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        var usage = Usage(DeviceKind.Camera, "a.exe");
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Idle, [], [usage]));

        Assert.Equal(0, pulses);
    }

    [Fact]
    public void Given_PulseSubscriber_When_Apply_Then_PropertiesAreUpdatedBeforePulseAndSenderIsViewModel()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        var usage = Usage(DeviceKind.Camera, "a.exe");
        object? sender = null;
        var stateInHandler = UsageState.Idle;
        var countInHandler = -1;
        viewModel.PulseRequested += (s, _) =>
        {
            sender = s;
            stateInHandler = viewModel.State;
            countInHandler = viewModel.AppCount;
        };

        viewModel.Apply(Change(UsageState.Camera, [usage], [usage]));

        Assert.Same(viewModel, sender);
        Assert.Equal(UsageState.Camera, stateInHandler);
        Assert.Equal(1, countInHandler);
    }

    [Fact]
    public void Given_NoPulseSubscriber_When_ApplyWithStartedUsage_Then_DoesNotThrow()
    {
        var viewModel = new IndicatorViewModel(new FakeIndicatorTexts(), TimeProvider.System);
        var usage = Usage(DeviceKind.Camera, "a.exe");

        var exception = Record.Exception(() => viewModel.Apply(Change(UsageState.Camera, [usage], [usage])));

        Assert.Null(exception);
    }

    private static IndicatorViewModel NewViewModel() => new(new FakeIndicatorTexts(), new FakeTimeProvider(Since));

    [Fact]
    public void Given_NullTexts_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new IndicatorViewModel(null!, TimeProvider.System));
    }

    [Fact]
    public void Given_NullTime_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new IndicatorViewModel(new FakeIndicatorTexts(), null!));
    }

    [Fact]
    public void Given_NewViewModel_When_Created_Then_GroupsAndToolTipAreEmpty()
    {
        var viewModel = NewViewModel();

        Assert.Empty(viewModel.Groups);
        Assert.Equal(string.Empty, viewModel.ToolTipText);
    }

    [Fact]
    public void Given_ActiveApps_When_Apply_Then_BuildsGroupsAndToolTip()
    {
        var viewModel = NewViewModel();

        viewModel.Apply(Change(
            UsageState.Both,
            [Usage(DeviceKind.Microphone, "b.exe"), Usage(DeviceKind.Camera, "a.exe")]));

        Assert.Equal([DeviceKind.Camera, DeviceKind.Microphone], viewModel.Groups.Select(g => g.Kind));
        Assert.Equal("Camera: a.exe (since 12:00)\nMicrophone: b.exe (since 12:00)", viewModel.ToolTipText);
    }

    [Fact]
    public void Given_NewList_When_Apply_Then_RaisesGroupsAndToolTipChanges()
    {
        var viewModel = NewViewModel();
        var names = TrackChanges(viewModel);

        viewModel.Apply(Change(UsageState.Camera, [Usage(DeviceKind.Camera, "a.exe")]));

        Assert.Contains(nameof(IndicatorViewModel.Groups), names);
        Assert.Contains(nameof(IndicatorViewModel.ToolTipText), names);
    }

    [Fact]
    public void Given_UsageInProgress_When_HideUntilNextUse_Then_IconIsHidden()
    {
        var viewModel = NewViewModel();
        viewModel.Apply(Change(UsageState.Camera, [Usage(DeviceKind.Camera, "a.exe")]));

        viewModel.HideUntilNextUse();

        Assert.False(viewModel.IsVisible);
        Assert.True(viewModel.IsHiddenUntilNextUse);
    }

    [Fact]
    public void Given_Idle_When_HideUntilNextUse_Then_DoesNothing()
    {
        var viewModel = NewViewModel();

        viewModel.HideUntilNextUse();

        Assert.False(viewModel.IsHiddenUntilNextUse);
    }

    [Fact]
    public void Given_UsageInProgress_When_HideCommandExecuted_Then_IconIsHidden()
    {
        var viewModel = NewViewModel();
        viewModel.Apply(Change(UsageState.Microphone, [Usage(DeviceKind.Microphone, "a.exe")]));

        viewModel.HideUntilNextUseCommand.Execute(null);

        Assert.True(viewModel.IsHiddenUntilNextUse);
        Assert.False(viewModel.IsVisible);
    }

    [Fact]
    public void Given_HiddenUntilNextUse_When_NewUsageWhileNotIdle_Then_StaysHiddenWithoutPulse()
    {
        var viewModel = NewViewModel();
        var first = Usage(DeviceKind.Camera, "a.exe");
        var second = Usage(DeviceKind.Microphone, "b.exe");
        viewModel.Apply(Change(UsageState.Camera, [first], [first]));
        viewModel.HideUntilNextUse();
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Both, [first, second], [second]));

        Assert.False(viewModel.IsVisible);
        Assert.True(viewModel.IsHiddenUntilNextUse);
        Assert.Equal(0, pulses);
    }

    [Fact]
    public void Given_HiddenUntilNextUse_When_IdleThenNewUsage_Then_ShowsIconAgainWithPulse()
    {
        var viewModel = NewViewModel();
        var usage = Usage(DeviceKind.Camera, "a.exe");
        viewModel.Apply(Change(UsageState.Camera, [usage], [usage]));
        viewModel.HideUntilNextUse();
        viewModel.Apply(Change(UsageState.Idle, []));
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        Assert.False(viewModel.IsHiddenUntilNextUse);
        viewModel.Apply(Change(UsageState.Camera, [usage], [usage]));

        Assert.True(viewModel.IsVisible);
        Assert.Equal(1, pulses);
    }

    [Fact]
    public void Given_VisibleIcon_When_TogglePanel_Then_OpensAndThenCloses()
    {
        var viewModel = NewViewModel();
        viewModel.Apply(Change(UsageState.Camera, [Usage(DeviceKind.Camera, "a.exe")]));

        viewModel.TogglePanel();
        Assert.True(viewModel.IsPanelOpen);

        viewModel.TogglePanel();
        Assert.False(viewModel.IsPanelOpen);
    }

    [Fact]
    public void Given_HiddenIcon_When_TogglePanelOrSetOpen_Then_StaysClosed()
    {
        var viewModel = NewViewModel();

        viewModel.TogglePanel();
        viewModel.IsPanelOpen = true;

        Assert.False(viewModel.IsPanelOpen);
    }

    [Fact]
    public void Given_OpenPanel_When_StateBecomesIdle_Then_PanelCloses()
    {
        var viewModel = NewViewModel();
        viewModel.Apply(Change(UsageState.Camera, [Usage(DeviceKind.Camera, "a.exe")]));
        viewModel.TogglePanel();

        viewModel.Apply(Change(UsageState.Idle, []));

        Assert.False(viewModel.IsPanelOpen);
    }

    [Fact]
    public void Given_OpenPanel_When_HideUntilNextUse_Then_PanelCloses()
    {
        var viewModel = NewViewModel();
        viewModel.Apply(Change(UsageState.Camera, [Usage(DeviceKind.Camera, "a.exe")]));
        viewModel.TogglePanel();

        viewModel.HideUntilNextUse();

        Assert.False(viewModel.IsPanelOpen);
    }

    [Theory]
    [InlineData(UsageState.Camera, PrivacySettings.CameraUri)]
    [InlineData(UsageState.Both, PrivacySettings.CameraUri)]
    [InlineData(UsageState.Microphone, PrivacySettings.MicrophoneUri)]
    [InlineData(UsageState.Idle, null)]
    public void Given_State_When_Apply_Then_PrivacySettingsUriFollowsState(UsageState state, string? expected)
    {
        var viewModel = NewViewModel();

        viewModel.Apply(Change(state, []));

        Assert.Equal(expected, viewModel.PrivacySettingsUri);
    }

    [Fact]
    public void Given_StateChange_When_Apply_Then_RaisesPrivacySettingsUriChanged()
    {
        var viewModel = NewViewModel();
        var names = TrackChanges(viewModel);

        viewModel.Apply(Change(UsageState.Camera, []));

        Assert.Contains(nameof(IndicatorViewModel.PrivacySettingsUri), names);
    }

    [Fact]
    public void Given_ExitSubscriber_When_ExitCommandExecuted_Then_RaisesExitRequested()
    {
        var viewModel = NewViewModel();
        object? sender = null;
        viewModel.ExitRequested += (s, _) => sender = s;

        viewModel.ExitCommand.Execute(null);

        Assert.Same(viewModel, sender);
    }

    [Fact]
    public void Given_NoExitSubscriber_When_ExitCommandExecuted_Then_DoesNotThrow()
    {
        var viewModel = NewViewModel();

        var exception = Record.Exception(() => viewModel.ExitCommand.Execute(null));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_Subscriber_When_SettingsCommandExecuted_Then_RaisesSettingsRequested()
    {
        var viewModel = NewViewModel();
        object? sender = null;
        var count = 0;
        viewModel.SettingsRequested += (s, _) =>
        {
            sender = s;
            count++;
        };

        viewModel.SettingsCommand.Execute(null);

        Assert.Equal(1, count);
        Assert.Same(viewModel, sender);
    }

    [Fact]
    public void Given_NoSubscriber_When_SettingsCommandExecuted_Then_DoesNotThrow()
    {
        var viewModel = NewViewModel();

        var exception = Record.Exception(() => viewModel.SettingsCommand.Execute(null));

        Assert.Null(exception);
    }
}
