using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;
using CamMicIndicator.Core.Tray;

namespace CamMicIndicator.Core.Tests.Tray;

public sealed class TrayIconViewModelTests
{
    private static readonly DateTime Since = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static DeviceUsage Usage(DeviceKind kind, string name) =>
        new(kind, name, name, Since, "Test", 1);

    private static UsageStateChangedEventArgs Change(UsageState current, IReadOnlyList<DeviceUsage> active) =>
        new(UsageState.Idle, current, active, [], [], false);

    private static List<string?> TrackChanges(TrayIconViewModel viewModel)
    {
        var names = new List<string?>();
        viewModel.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void Given_NullTexts_When_Created_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new TrayIconViewModel(null!));
    }

    [Fact]
    public void Given_NewViewModel_When_Created_Then_HasInitialValues()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());

        Assert.Equal(UsageState.Idle, viewModel.State);
        Assert.Equal(TrayIconKind.Idle, viewModel.IconKind);
        Assert.Equal("Idle", viewModel.ToolTipText);
        Assert.False(viewModel.IsPaused);
    }

    [Fact]
    public void Given_NullChange_When_Apply_Then_ThrowsArgumentNullException()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());

        Assert.Throws<ArgumentNullException>(() => viewModel.Apply(null!));
    }

    [Theory]
    [InlineData(UsageState.Idle, TrayIconKind.Idle)]
    [InlineData(UsageState.Microphone, TrayIconKind.Active)]
    [InlineData(UsageState.Camera, TrayIconKind.Active)]
    [InlineData(UsageState.Both, TrayIconKind.Active)]
    public void Given_State_When_Apply_Then_ExposesIconKind(UsageState state, TrayIconKind expected)
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        viewModel.Apply(Change(UsageState.Both, []));

        viewModel.Apply(Change(state, []));

        Assert.Equal(state, viewModel.State);
        Assert.Equal(expected, viewModel.IconKind);
    }

    [Fact]
    public void Given_ActiveUsages_When_Apply_Then_UpdatesToolTip()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());

        viewModel.Apply(Change(UsageState.Both, [Usage(DeviceKind.Camera, "Teams"), Usage(DeviceKind.Microphone, "Zoom")]));

        Assert.Equal("Camera: Teams\nMicrophone: Zoom", viewModel.ToolTipText);
    }

    [Fact]
    public void Given_StateChanges_When_Apply_Then_RaisesStateIconKindAndToolTipChanged()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        var names = TrackChanges(viewModel);

        viewModel.Apply(Change(UsageState.Camera, [Usage(DeviceKind.Camera, "Teams")]));

        Assert.Contains(nameof(TrayIconViewModel.State), names);
        Assert.Contains(nameof(TrayIconViewModel.IconKind), names);
        Assert.Contains(nameof(TrayIconViewModel.ToolTipText), names);
    }

    [Fact]
    public void Given_SameStateWithOtherApps_When_Apply_Then_DoesNotRaiseIconKindButUpdatesToolTip()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        viewModel.Apply(Change(UsageState.Camera, [Usage(DeviceKind.Camera, "Teams")]));
        var names = TrackChanges(viewModel);

        viewModel.Apply(Change(UsageState.Camera, [Usage(DeviceKind.Camera, "Zoom")]));

        Assert.DoesNotContain(nameof(TrayIconViewModel.State), names);
        Assert.DoesNotContain(nameof(TrayIconViewModel.IconKind), names);
        Assert.Contains(nameof(TrayIconViewModel.ToolTipText), names);
        Assert.Equal("Camera: Zoom", viewModel.ToolTipText);
    }

    [Fact]
    public void Given_Idle_When_PausedSet_Then_RebuildsToolTipAndRaisesChanged()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        var names = TrackChanges(viewModel);

        viewModel.IsPaused = true;

        Assert.True(viewModel.IsPaused);
        Assert.Equal("Idle\nPaused", viewModel.ToolTipText);
        Assert.Contains(nameof(TrayIconViewModel.IsPaused), names);
        Assert.Contains(nameof(TrayIconViewModel.ToolTipText), names);
    }

    [Fact]
    public void Given_PausedWithActiveUsage_When_Unpaused_Then_ToolTipDropsPausedLine()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        viewModel.Apply(Change(UsageState.Microphone, [Usage(DeviceKind.Microphone, "Zoom")]));
        viewModel.IsPaused = true;
        Assert.Equal("Microphone: Zoom\nPaused", viewModel.ToolTipText);

        viewModel.IsPaused = false;

        Assert.Equal("Microphone: Zoom", viewModel.ToolTipText);
    }

    [Fact]
    public void Given_SamePausedValue_When_PausedSet_Then_DoesNotRaiseChanged()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        var names = TrackChanges(viewModel);

        viewModel.IsPaused = false;

        Assert.Empty(names);
    }

    [Fact]
    public void Given_Subscriber_When_ExitCommandExecuted_Then_RaisesExitRequested()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        object? sender = null;
        var count = 0;
        viewModel.ExitRequested += (s, _) =>
        {
            sender = s;
            count++;
        };

        viewModel.ExitCommand.Execute(null);

        Assert.Equal(1, count);
        Assert.Same(viewModel, sender);
    }

    [Fact]
    public void Given_NoSubscriber_When_ExitCommandExecuted_Then_DoesNotThrow()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());

        var exception = Record.Exception(() => viewModel.ExitCommand.Execute(null));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_Subscriber_When_SettingsCommandExecuted_Then_RaisesSettingsRequested()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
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
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());

        var exception = Record.Exception(() => viewModel.SettingsCommand.Execute(null));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_NullSettings_When_ApplySettings_Then_ThrowsArgumentNullException()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());

        Assert.Throws<ArgumentNullException>(() => viewModel.ApplySettings(null!));
    }

    [Fact]
    public void Given_ClickThroughSetting_When_ApplySettings_Then_IsClickThroughFollowsAndRaisesOnlyOnChange()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        var names = TrackChanges(viewModel);

        viewModel.ApplySettings(new AppSettings { ClickThrough = false });
        Assert.False(viewModel.IsClickThrough);
        Assert.Empty(names);

        viewModel.ApplySettings(new AppSettings { ClickThrough = true });
        Assert.True(viewModel.IsClickThrough);
        Assert.Equal([nameof(TrayIconViewModel.IsClickThrough)], names);

        viewModel.ApplySettings(new AppSettings { ClickThrough = true });
        Assert.Single(names);

        viewModel.ApplySettings(new AppSettings { ClickThrough = false });
        Assert.False(viewModel.IsClickThrough);
        Assert.Equal(2, names.Count);
    }

    [Fact]
    public void Given_HistorySetting_When_ApplySettings_Then_IsHistoryEnabledFollowsAndRaisesOnlyOnChange()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        var names = TrackChanges(viewModel);
        Assert.False(viewModel.IsHistoryEnabled);

        viewModel.ApplySettings(new AppSettings { HistoryEnabled = false });
        Assert.Empty(names);

        viewModel.ApplySettings(new AppSettings { HistoryEnabled = true });
        Assert.True(viewModel.IsHistoryEnabled);
        Assert.Equal([nameof(TrayIconViewModel.IsHistoryEnabled)], names);

        viewModel.ApplySettings(new AppSettings { HistoryEnabled = true });
        Assert.Single(names);

        viewModel.ApplySettings(new AppSettings { HistoryEnabled = false });
        Assert.False(viewModel.IsHistoryEnabled);
        Assert.Equal(2, names.Count);
    }

    [Fact]
    public void Given_Subscriber_When_HistoryCommandExecuted_Then_RaisesHistoryRequested()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        object? sender = null;
        var count = 0;
        viewModel.HistoryRequested += (s, _) =>
        {
            sender = s;
            count++;
        };

        viewModel.HistoryCommand.Execute(null);

        Assert.Equal(1, count);
        Assert.Same(viewModel, sender);
    }

    [Fact]
    public void Given_NoSubscriber_When_HistoryCommandExecuted_Then_DoesNotThrow()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());

        var exception = Record.Exception(() => viewModel.HistoryCommand.Execute(null));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_ClickThroughToggles_When_ApplySettings_Then_DisableCommandCanExecuteFollowsAndNotifies()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        var notifications = 0;
        viewModel.DisableClickThroughCommand.CanExecuteChanged += (_, _) => notifications++;
        Assert.False(viewModel.DisableClickThroughCommand.CanExecute(null));

        viewModel.ApplySettings(new AppSettings { ClickThrough = true });
        Assert.True(viewModel.DisableClickThroughCommand.CanExecute(null));
        Assert.Equal(1, notifications);

        viewModel.ApplySettings(new AppSettings { ClickThrough = false });
        Assert.False(viewModel.DisableClickThroughCommand.CanExecute(null));
        Assert.Equal(2, notifications);
    }

    [Fact]
    public void Given_Subscriber_When_DisableClickThroughCommandExecuted_Then_RaisesDisableClickThroughRequested()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());
        object? sender = null;
        var count = 0;
        viewModel.DisableClickThroughRequested += (s, _) =>
        {
            sender = s;
            count++;
        };

        viewModel.DisableClickThroughCommand.Execute(null);

        Assert.Equal(1, count);
        Assert.Same(viewModel, sender);
    }

    [Fact]
    public void Given_NoSubscriber_When_DisableClickThroughCommandExecuted_Then_DoesNotThrow()
    {
        var viewModel = new TrayIconViewModel(new FakeTrayTexts());

        var exception = Record.Exception(() => viewModel.DisableClickThroughCommand.Execute(null));

        Assert.Null(exception);
    }
}
