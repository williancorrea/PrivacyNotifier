using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Overlay;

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
        var viewModel = new IndicatorViewModel();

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
        var viewModel = new IndicatorViewModel();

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
        var viewModel = new IndicatorViewModel();

        viewModel.Apply(Change(state, []));

        Assert.Equal(state, viewModel.State);
        Assert.Equal(camera, viewModel.ShowsCamera);
        Assert.Equal(microphone, viewModel.ShowsMicrophone);
        Assert.Equal(visible, viewModel.IsVisible);
    }

    [Fact]
    public void Given_TwoAppsOnMicrophone_When_Apply_Then_AppCountIsTwo()
    {
        var viewModel = new IndicatorViewModel();
        IReadOnlyList<DeviceUsage> active =
            [Usage(DeviceKind.Microphone, "a.exe"), Usage(DeviceKind.Microphone, "b.exe")];

        viewModel.Apply(Change(UsageState.Microphone, active));

        Assert.Equal(2, viewModel.AppCount);
        Assert.True(viewModel.ShowsAppCount);
    }

    [Fact]
    public void Given_SameAppOnCameraAndMicrophone_When_Apply_Then_AppCountIsOne()
    {
        var viewModel = new IndicatorViewModel();
        IReadOnlyList<DeviceUsage> active =
            [Usage(DeviceKind.Camera, "a.exe"), Usage(DeviceKind.Microphone, "a.exe")];

        viewModel.Apply(Change(UsageState.Both, active));

        Assert.Equal(1, viewModel.AppCount);
        Assert.False(viewModel.ShowsAppCount);
    }

    [Fact]
    public void Given_AppIdsDifferingByCase_When_Apply_Then_CountsThemSeparately()
    {
        var viewModel = new IndicatorViewModel();
        IReadOnlyList<DeviceUsage> active =
            [Usage(DeviceKind.Camera, "App.exe"), Usage(DeviceKind.Camera, "app.exe")];

        viewModel.Apply(Change(UsageState.Camera, active));

        Assert.Equal(2, viewModel.AppCount);
    }

    [Fact]
    public void Given_NoApps_When_Apply_Then_AppCountIsZeroAndCounterHidden()
    {
        var viewModel = new IndicatorViewModel();

        viewModel.Apply(Change(UsageState.Idle, []));

        Assert.Equal(0, viewModel.AppCount);
        Assert.False(viewModel.ShowsAppCount);
    }

    [Fact]
    public void Given_Change_When_Apply_Then_ActiveAppsIsTheEventList()
    {
        var viewModel = new IndicatorViewModel();
        IReadOnlyList<DeviceUsage> active = [Usage(DeviceKind.Camera, "a.exe")];

        viewModel.Apply(Change(UsageState.Camera, active));

        Assert.Same(active, viewModel.ActiveApps);
    }

    [Fact]
    public void Given_StateAndCountChange_When_Apply_Then_RaisesDependentPropertyChanges()
    {
        var viewModel = new IndicatorViewModel();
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
        var viewModel = new IndicatorViewModel();
        IReadOnlyList<DeviceUsage> active = [Usage(DeviceKind.Camera, "a.exe")];
        viewModel.Apply(Change(UsageState.Camera, active));
        var names = TrackChanges(viewModel);

        viewModel.Apply(Change(UsageState.Camera, active));

        Assert.Empty(names);
    }

    [Fact]
    public void Given_PausedFalse_When_SetTrue_Then_RaisesPropertyChangedOnce()
    {
        var viewModel = new IndicatorViewModel();
        var names = TrackChanges(viewModel);

        viewModel.IsPaused = true;

        Assert.True(viewModel.IsPaused);
        Assert.Equal([nameof(IndicatorViewModel.IsPaused)], names);
    }

    [Fact]
    public void Given_PausedTrue_When_SetTrueAgain_Then_DoesNotRaisePropertyChanged()
    {
        var viewModel = new IndicatorViewModel { IsPaused = true };
        var names = TrackChanges(viewModel);

        viewModel.IsPaused = true;

        Assert.Empty(names);
    }

    [Fact]
    public void Given_StartedUsageAndVisibleState_When_Apply_Then_RaisesPulseRequested()
    {
        var viewModel = new IndicatorViewModel();
        var usage = Usage(DeviceKind.Camera, "a.exe");
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Camera, [usage], [usage]));

        Assert.Equal(1, pulses);
    }

    [Fact]
    public void Given_InitialEventWithStartedUsage_When_Apply_Then_RaisesPulseRequested()
    {
        var viewModel = new IndicatorViewModel();
        var usage = Usage(DeviceKind.Microphone, "a.exe");
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Microphone, [usage], [usage], isInitial: true));

        Assert.Equal(1, pulses);
    }

    [Fact]
    public void Given_NoStartedUsage_When_Apply_Then_DoesNotRaisePulseRequested()
    {
        var viewModel = new IndicatorViewModel();
        var usage = Usage(DeviceKind.Camera, "a.exe");
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Camera, [usage]));

        Assert.Equal(0, pulses);
    }

    [Fact]
    public void Given_StartedUsageButIdleState_When_Apply_Then_DoesNotRaisePulseRequested()
    {
        var viewModel = new IndicatorViewModel();
        var usage = Usage(DeviceKind.Camera, "a.exe");
        var pulses = 0;
        viewModel.PulseRequested += (_, _) => pulses++;

        viewModel.Apply(Change(UsageState.Idle, [], [usage]));

        Assert.Equal(0, pulses);
    }

    [Fact]
    public void Given_PulseSubscriber_When_Apply_Then_PropertiesAreUpdatedBeforePulseAndSenderIsViewModel()
    {
        var viewModel = new IndicatorViewModel();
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
        var viewModel = new IndicatorViewModel();
        var usage = Usage(DeviceKind.Camera, "a.exe");

        var exception = Record.Exception(() => viewModel.Apply(Change(UsageState.Camera, [usage], [usage])));

        Assert.Null(exception);
    }
}
