using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Startup;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Startup;

public sealed class StartWithWindowsOptionTests
{
    private readonly RecordingDebugLog _log = new();

    private (StartWithWindowsOption Option, FakeStartupService Startup, FakeSettingsService Settings) Create(
        StartupState state, bool preference = true)
    {
        var startup = new FakeStartupService(state);
        var settings = new FakeSettingsService(new AppSettings { StartWithWindows = preference });
        return (new StartWithWindowsOption(startup, settings, _log), startup, settings);
    }

    private static List<string?> TrackChanges(StartWithWindowsOption option)
    {
        var names = new List<string?>();
        option.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void Given_NullStartup_When_Create_Then_ThrowsArgumentNull()
    {
        var settings = new FakeSettingsService(new AppSettings());

        Assert.Throws<ArgumentNullException>(() => new StartWithWindowsOption(null!, settings, _log));
    }

    [Fact]
    public void Given_NullSettings_When_Create_Then_ThrowsArgumentNull()
    {
        var startup = new FakeStartupService(StartupState.Disabled);

        Assert.Throws<ArgumentNullException>(() => new StartWithWindowsOption(startup, null!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Create_Then_ThrowsArgumentNull()
    {
        var startup = new FakeStartupService(StartupState.Disabled);
        var settings = new FakeSettingsService(new AppSettings());

        Assert.Throws<ArgumentNullException>(() => new StartWithWindowsOption(startup, settings, null!));
    }

    [Theory]
    [InlineData(StartupState.Enabled, true, false)]
    [InlineData(StartupState.Disabled, false, false)]
    [InlineData(StartupState.DisabledByWindows, false, true)]
    public void Given_InitialState_When_Create_Then_ExposesIt(StartupState state, bool isChecked, bool disabledByWindows)
    {
        var (option, _, _) = Create(state);

        Assert.Equal(state, option.State);
        Assert.Equal(isChecked, option.IsChecked);
        Assert.Equal(disabledByWindows, option.IsDisabledByWindows);
        Assert.NotNull(option.ToggleCommand);
    }

    [Fact]
    public void Given_StateChanged_When_Refresh_Then_RaisesAllThreeNotifications()
    {
        var (option, startup, _) = Create(StartupState.Disabled);
        var changes = TrackChanges(option);
        startup.State = StartupState.Enabled;

        option.Refresh();

        Assert.Equal(StartupState.Enabled, option.State);
        Assert.Equal([nameof(StartWithWindowsOption.State), nameof(StartWithWindowsOption.IsChecked), nameof(StartWithWindowsOption.IsDisabledByWindows)], changes);
    }

    [Fact]
    public void Given_StateUnchanged_When_Refresh_Then_RaisesNothing()
    {
        var (option, _, _) = Create(StartupState.Enabled);
        var changes = TrackChanges(option);

        option.Refresh();

        Assert.Empty(changes);
    }

    [Fact]
    public void Given_Disabled_When_Toggle_Then_EnablesAndSavesPreferenceTrue()
    {
        var (option, startup, settings) = Create(StartupState.Disabled, preference: false);

        option.ToggleCommand.Execute(null);

        Assert.Equal(1, startup.EnableCalls);
        Assert.Equal(0, startup.DisableCalls);
        Assert.True(settings.Current.StartWithWindows);
        Assert.Equal(StartupState.Enabled, option.State);
        Assert.True(option.IsChecked);
        Assert.Contains(_log.Messages, m => m.Contains("state is now Enabled", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_Enabled_When_Toggle_Then_DisablesAndSavesPreferenceFalse()
    {
        var (option, startup, settings) = Create(StartupState.Enabled, preference: true);

        option.ToggleCommand.Execute(null);

        Assert.Equal(1, startup.DisableCalls);
        Assert.Equal(0, startup.EnableCalls);
        Assert.False(settings.Current.StartWithWindows);
        Assert.Equal(StartupState.Disabled, option.State);
        Assert.False(option.IsChecked);
    }

    [Fact]
    public void Given_DisabledByWindows_When_Toggle_Then_RaisesRequestAndChangesNothing()
    {
        var (option, startup, settings) = Create(StartupState.DisabledByWindows, preference: true);
        object? sender = null;
        var raised = 0;
        option.OpenWindowsStartupSettingsRequested += (s, _) =>
        {
            sender = s;
            raised++;
        };

        option.ToggleCommand.Execute(null);

        Assert.Equal(1, raised);
        Assert.Same(option, sender);
        Assert.Equal(0, startup.EnableCalls);
        Assert.Equal(0, startup.DisableCalls);
        Assert.Equal(0, settings.UpdateCalls);
        Assert.True(settings.Current.StartWithWindows);
        Assert.Equal(StartupState.DisabledByWindows, option.State);
        Assert.Contains(_log.Messages, m => m.Contains("disabled by Windows", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_DisabledByWindowsAndNoSubscribers_When_Toggle_Then_DoesNotThrow()
    {
        var (option, _, settings) = Create(StartupState.DisabledByWindows);

        option.ToggleCommand.Execute(null);

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_StateChangedOutsideTheApp_When_Toggle_Then_UsesTheFreshState()
    {
        var (option, startup, settings) = Create(StartupState.Disabled, preference: false);
        startup.State = StartupState.Enabled;

        option.ToggleCommand.Execute(null);

        Assert.Equal(1, startup.DisableCalls);
        Assert.Equal(0, startup.EnableCalls);
        Assert.False(settings.Current.StartWithWindows);
    }

    [Fact]
    public void Given_Disabled_When_Toggle_Then_RaisesStateNotifications()
    {
        var (option, _, _) = Create(StartupState.Disabled);
        var changes = TrackChanges(option);

        option.ToggleCommand.Execute(null);

        Assert.Contains(nameof(StartWithWindowsOption.State), changes);
        Assert.Contains(nameof(StartWithWindowsOption.IsChecked), changes);
        Assert.Contains(nameof(StartWithWindowsOption.IsDisabledByWindows), changes);
    }

    [Fact]
    public void Given_Subscriber_When_OpenWindowsStartupSettingsCommandExecuted_Then_RaisesRequestAndLogs()
    {
        var (option, startup, settings) = Create(StartupState.Enabled);
        object? sender = null;
        var count = 0;
        option.OpenWindowsStartupSettingsRequested += (s, _) =>
        {
            sender = s;
            count++;
        };

        option.OpenWindowsStartupSettingsCommand.Execute(null);

        Assert.Equal(1, count);
        Assert.Same(option, sender);
        Assert.Equal(0, startup.EnableCalls);
        Assert.Equal(0, startup.DisableCalls);
        Assert.Equal(0, settings.UpdateCalls);
        Assert.Contains("Opening the Windows startup settings.", _log.Messages);
    }

    [Fact]
    public void Given_NoSubscriber_When_OpenWindowsStartupSettingsCommandExecuted_Then_DoesNotThrow()
    {
        var (option, _, _) = Create(StartupState.DisabledByWindows);

        var exception = Record.Exception(() => option.OpenWindowsStartupSettingsCommand.Execute(null));

        Assert.Null(exception);
    }
}
