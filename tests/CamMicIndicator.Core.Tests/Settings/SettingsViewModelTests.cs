using CamMicIndicator.Core.Localization;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Startup;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Settings;

public sealed class SettingsViewModelTests
{
    private readonly RecordingDebugLog _log = new();

    private (SettingsViewModel ViewModel, FakeSettingsService Settings, FakeStartupService Startup, StartWithWindowsOption Option) Create(
        AppSettings? initial = null, StartupState state = StartupState.Disabled)
    {
        var settings = new FakeSettingsService(initial ?? new AppSettings());
        var startup = new FakeStartupService(state);
        var option = new StartWithWindowsOption(startup, settings, _log);
        var viewModel = new SettingsViewModel(settings, option, new FakeSettingsTexts(), "1.2.3", _log);
        return (viewModel, settings, startup, option);
    }

    private static LanguageOption Option(SettingsViewModel viewModel, string language) =>
        Assert.Single(viewModel.LanguageOptions, o => o.Language == language);

    private static List<string?> TrackChanges(SettingsViewModel viewModel)
    {
        var names = new List<string?>();
        viewModel.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void Given_NullSettings_When_Create_Then_ThrowsArgumentNull()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var option = new StartWithWindowsOption(new FakeStartupService(StartupState.Disabled), settings, _log);

        Assert.Throws<ArgumentNullException>(() => new SettingsViewModel(null!, option, new FakeSettingsTexts(), "1", _log));
    }

    [Fact]
    public void Given_NullStartupOption_When_Create_Then_ThrowsArgumentNull()
    {
        var settings = new FakeSettingsService(new AppSettings());

        Assert.Throws<ArgumentNullException>(() => new SettingsViewModel(settings, null!, new FakeSettingsTexts(), "1", _log));
    }

    [Fact]
    public void Given_NullTexts_When_Create_Then_ThrowsArgumentNull()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var option = new StartWithWindowsOption(new FakeStartupService(StartupState.Disabled), settings, _log);

        Assert.Throws<ArgumentNullException>(() => new SettingsViewModel(settings, option, null!, "1", _log));
    }

    [Fact]
    public void Given_NullVersion_When_Create_Then_ThrowsArgumentNull()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var option = new StartWithWindowsOption(new FakeStartupService(StartupState.Disabled), settings, _log);

        Assert.Throws<ArgumentNullException>(() => new SettingsViewModel(settings, option, new FakeSettingsTexts(), null!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Create_Then_ThrowsArgumentNull()
    {
        var settings = new FakeSettingsService(new AppSettings());
        var option = new StartWithWindowsOption(new FakeStartupService(StartupState.Disabled), settings, _log);

        Assert.Throws<ArgumentNullException>(() => new SettingsViewModel(settings, option, new FakeSettingsTexts(), "1", null!));
    }

    [Fact]
    public void Given_Version_When_Create_Then_VersionTextUsesTheTexts()
    {
        var (viewModel, _, _, _) = Create();

        Assert.Equal("Version 1.2.3", viewModel.VersionText);
    }

    [Fact]
    public void Given_Settings_When_Read_Then_ExposesEveryPreference()
    {
        var (viewModel, _, _, _) = Create(new AppSettings
        {
            NotifyOnStart = true,
            NotifyOnStop = true,
            ShowFloatingIcon = false,
            FloatingIconMode = FloatingIconMode.Always,
            IconSize = 50,
            IconOpacity = 0.5,
            ClickThrough = true,
            HideFromScreenCapture = true,
        });

        Assert.True(viewModel.NotifyOnStart);
        Assert.True(viewModel.NotifyOnStop);
        Assert.False(viewModel.ShowFloatingIcon);
        Assert.False(viewModel.IsShownOnlyWhenActive);
        Assert.True(viewModel.IsAlwaysShown);
        Assert.Equal(50, viewModel.IconSize);
        Assert.Equal("50 px", viewModel.IconSizeText);
        Assert.Equal(0.5, viewModel.IconOpacity);
        Assert.Equal("50%", viewModel.IconOpacityText);
        Assert.True(viewModel.ClickThrough);
        Assert.True(viewModel.HideFromScreenCapture);
    }

    [Fact]
    public void Given_DefaultMode_When_Read_Then_OnlyWhenActiveIsSelected()
    {
        var (viewModel, _, _, _) = Create();

        Assert.True(viewModel.IsShownOnlyWhenActive);
        Assert.False(viewModel.IsAlwaysShown);
    }

    [Fact]
    public void Given_NewValues_When_BooleanPropertiesSet_Then_UpdatesTheSettings()
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.NotifyOnStart = false;
        viewModel.NotifyOnStop = true;
        viewModel.ShowFloatingIcon = false;
        viewModel.ClickThrough = true;
        viewModel.HideFromScreenCapture = true;

        Assert.Equal(5, settings.UpdateCalls);
        Assert.False(settings.Current.NotifyOnStart);
        Assert.True(settings.Current.NotifyOnStop);
        Assert.False(settings.Current.ShowFloatingIcon);
        Assert.True(settings.Current.ClickThrough);
        Assert.True(settings.Current.HideFromScreenCapture);
    }

    [Fact]
    public void Given_SameValues_When_BooleanPropertiesSet_Then_DoesNotUpdate()
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.NotifyOnStart = true;
        viewModel.NotifyOnStop = false;
        viewModel.ShowFloatingIcon = true;
        viewModel.ClickThrough = false;
        viewModel.HideFromScreenCapture = false;

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_OnlyWhenActive_When_IsAlwaysShownSetTrue_Then_ModeBecomesAlways()
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.IsAlwaysShown = true;

        Assert.Equal(FloatingIconMode.Always, settings.Current.FloatingIconMode);
        Assert.Equal(1, settings.UpdateCalls);
    }

    [Fact]
    public void Given_Always_When_IsShownOnlyWhenActiveSetTrue_Then_ModeBecomesOnlyWhenActive()
    {
        var (viewModel, settings, _, _) = Create(new AppSettings { FloatingIconMode = FloatingIconMode.Always });

        viewModel.IsShownOnlyWhenActive = true;

        Assert.Equal(FloatingIconMode.OnlyWhenActive, settings.Current.FloatingIconMode);
        Assert.Equal(1, settings.UpdateCalls);
    }

    [Fact]
    public void Given_ModeAlreadySelected_When_RadioSetTrue_Then_DoesNotUpdate()
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.IsShownOnlyWhenActive = true;

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_Radios_When_SetFalse_Then_ChangesNothing()
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.IsShownOnlyWhenActive = false;
        viewModel.IsAlwaysShown = false;

        Assert.Equal(0, settings.UpdateCalls);
        Assert.Equal(FloatingIconMode.OnlyWhenActive, settings.Current.FloatingIconMode);
    }

    [Theory]
    [InlineData(30, 30)]
    [InlineData(5, AppSettings.MinIconSize)]
    [InlineData(500, AppSettings.MaxIconSize)]
    public void Given_Size_When_IconSizeSet_Then_StoresTheClampedValue(int value, int expected)
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.IconSize = value;

        Assert.Equal(expected, settings.Current.IconSize);
        Assert.Equal(1, settings.UpdateCalls);
    }

    [Theory]
    [InlineData(AppSettings.DefaultIconSize)]
    [InlineData(1)]
    public void Given_ResultingSizeEqualsCurrent_When_IconSizeSet_Then_DoesNotUpdate(int value)
    {
        var (viewModel, settings, _, _) = Create(new AppSettings { IconSize = value == 1 ? AppSettings.MinIconSize : value });

        viewModel.IconSize = value;

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Theory]
    [InlineData(0.7, 0.7)]
    [InlineData(0.456, 0.46)]
    [InlineData(0.1, AppSettings.MinIconOpacity)]
    [InlineData(3.0, AppSettings.MaxIconOpacity)]
    public void Given_Opacity_When_IconOpacitySet_Then_StoresTheRoundedClampedValue(double value, double expected)
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.IconOpacity = value;

        Assert.Equal(expected, settings.Current.IconOpacity);
        Assert.Equal(1, settings.UpdateCalls);
    }

    [Fact]
    public void Given_NaN_When_IconOpacitySet_Then_KeepsTheCurrentValue()
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.IconOpacity = double.NaN;

        Assert.Equal(AppSettings.DefaultIconOpacity, settings.Current.IconOpacity);
        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_SameOpacity_When_IconOpacitySet_Then_DoesNotUpdate()
    {
        var (viewModel, settings, _, _) = Create();

        viewModel.IconOpacity = AppSettings.DefaultIconOpacity;

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_StartupDisabled_When_StartWithWindowsSetTrue_Then_EnablesIt()
    {
        var (viewModel, _, startup, _) = Create(state: StartupState.Disabled);
        var changes = TrackChanges(viewModel);

        viewModel.StartWithWindows = true;

        Assert.Equal(1, startup.EnableCalls);
        Assert.True(viewModel.StartWithWindows);
        Assert.Contains(nameof(SettingsViewModel.StartWithWindows), changes);
    }

    [Fact]
    public void Given_StartupEnabled_When_StartWithWindowsSetFalse_Then_DisablesIt()
    {
        var (viewModel, _, startup, _) = Create(state: StartupState.Enabled);

        viewModel.StartWithWindows = false;

        Assert.Equal(1, startup.DisableCalls);
        Assert.False(viewModel.StartWithWindows);
    }

    [Fact]
    public void Given_SameValue_When_StartWithWindowsSet_Then_DoesNotToggleButRaisesPropertyChanged()
    {
        var (viewModel, _, startup, _) = Create(state: StartupState.Enabled);
        var changes = TrackChanges(viewModel);

        viewModel.StartWithWindows = true;

        Assert.Equal(0, startup.EnableCalls);
        Assert.Equal(0, startup.DisableCalls);
        Assert.Equal([nameof(SettingsViewModel.StartWithWindows)], changes);
    }

    [Fact]
    public void Given_DisabledByWindows_When_StartWithWindowsSetTrue_Then_RequestsWindowsSettingsAndKeepsState()
    {
        var (viewModel, _, startup, option) = Create(state: StartupState.DisabledByWindows);
        var requests = 0;
        option.OpenWindowsStartupSettingsRequested += (_, _) => requests++;

        viewModel.StartWithWindows = true;

        Assert.Equal(1, requests);
        Assert.Equal(0, startup.EnableCalls);
        Assert.Equal(StartupState.DisabledByWindows, option.State);
        Assert.False(viewModel.StartWithWindows);
        Assert.True(viewModel.IsStartupDisabledByWindows);
    }

    [Fact]
    public void Given_StartupNotDisabledByWindows_When_Read_Then_IsStartupDisabledByWindowsIsFalse()
    {
        var (viewModel, _, _, _) = Create(state: StartupState.Enabled);

        Assert.False(viewModel.IsStartupDisabledByWindows);
    }

    [Fact]
    public void Given_Option_When_ReadCommand_Then_IsTheOptionsCommand()
    {
        var (viewModel, _, _, option) = Create();

        Assert.Same(option.OpenWindowsStartupSettingsCommand, viewModel.OpenWindowsStartupSettingsCommand);
    }

    [Fact]
    public void Given_SettingsChanged_When_Raised_Then_RaisesPropertyChangedWithEmptyName()
    {
        var (viewModel, settings, _, _) = Create();
        var changes = TrackChanges(viewModel);

        settings.Update(s => s with { IconSize = 30 });

        Assert.Equal([string.Empty], changes);
    }

    [Fact]
    public void Given_OptionStateChanges_When_Refresh_Then_RaisesStartupProperties()
    {
        var (viewModel, _, startup, _) = Create(state: StartupState.Disabled);
        var changes = TrackChanges(viewModel);
        startup.State = StartupState.Enabled;

        viewModel.Refresh();

        Assert.Equal([nameof(SettingsViewModel.StartWithWindows), nameof(SettingsViewModel.IsStartupDisabledByWindows)], changes);
        Assert.True(viewModel.StartWithWindows);
    }

    [Fact]
    public void Given_NoStateChange_When_Refresh_Then_RaisesNothing()
    {
        var (viewModel, _, _, _) = Create(state: StartupState.Enabled);
        var changes = TrackChanges(viewModel);

        viewModel.Refresh();

        Assert.Empty(changes);
    }

    [Fact]
    public void Given_ChangedPreferences_When_RestoreDefaults_Then_KeepsPositionAndIgnoredApps()
    {
        var position = new IconPosition(null, 10, 20);
        var apps = new[] { new IgnoredApp("id", "Name") };
        var (viewModel, settings, _, _) = Create(new AppSettings
        {
            NotifyOnStart = false,
            IconSize = 60,
            IconOpacity = 0.5,
            FloatingIconMode = FloatingIconMode.Always,
            ClickThrough = true,
            Position = position,
            IgnoredApps = apps,
        }, StartupState.Enabled);

        viewModel.RestoreDefaultsCommand.Execute(null);

        Assert.True(settings.Current.NotifyOnStart);
        Assert.Equal(AppSettings.DefaultIconSize, settings.Current.IconSize);
        Assert.Equal(AppSettings.DefaultIconOpacity, settings.Current.IconOpacity);
        Assert.Equal(FloatingIconMode.OnlyWhenActive, settings.Current.FloatingIconMode);
        Assert.False(settings.Current.ClickThrough);
        Assert.Equal(position, settings.Current.Position);
        Assert.Same(apps, settings.Current.IgnoredApps);
        Assert.Contains(_log.Messages, m => m.StartsWith("Settings restored to the defaults", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_HistoryOnWith90Days_When_RestoreDefaults_Then_KeepsHistorySettings()
    {
        var (viewModel, settings, _, _) = Create(new AppSettings
        {
            HistoryEnabled = true,
            HistoryRetentionDays = 90,
            IconSize = 60,
        }, StartupState.Enabled);

        viewModel.RestoreDefaultsCommand.Execute(null);

        Assert.True(settings.Current.HistoryEnabled);
        Assert.Equal(90, settings.Current.HistoryRetentionDays);
        Assert.Equal(AppSettings.DefaultIconSize, settings.Current.IconSize);
    }

    [Fact]
    public void Given_ViewModel_When_LanguageOptionsRead_Then_BuiltFromChoicesWithTexts()
    {
        var (viewModel, _, _, _) = Create();

        var expected = AppLanguages.Choices
            .Select(c => new LanguageOption(c, c == AppLanguages.System ? "System" : $"Language {c}"));
        Assert.Equal(expected, viewModel.LanguageOptions);
    }

    public static TheoryData<string> SavedLanguages
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var choice in AppLanguages.Choices)
            {
                data.Add(choice);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(SavedLanguages))]
    public void Given_SavedLanguage_When_SelectedLanguageRead_Then_MatchingOption(string language)
    {
        var (viewModel, _, _, _) = Create(new AppSettings { Language = language });

        Assert.Equal(Option(viewModel, language), viewModel.SelectedLanguage);
    }

    [Fact]
    public void Given_UnknownSavedLanguage_When_SelectedLanguageRead_Then_FirstOption()
    {
        var (viewModel, _, _, _) = Create(new AppSettings { Language = "el" });

        Assert.Equal(viewModel.LanguageOptions[0], viewModel.SelectedLanguage);
    }

    [Fact]
    public void Given_AnotherOption_When_SelectedLanguageSet_Then_UpdatesSettingsAndRaisesChange()
    {
        var (viewModel, settings, _, _) = Create();
        var changes = TrackChanges(viewModel);

        viewModel.SelectedLanguage = Option(viewModel, "en");

        Assert.Equal("en", settings.Current.Language);
        Assert.Equal(1, settings.UpdateCalls);
        Assert.Contains(string.Empty, changes);
    }

    [Fact]
    public void Given_SameOption_When_SelectedLanguageSet_Then_DoesNothing()
    {
        var (viewModel, settings, _, _) = Create(new AppSettings { Language = "es" });

        viewModel.SelectedLanguage = Option(viewModel, "es");

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_Null_When_SelectedLanguageSet_Then_DoesNothing()
    {
        var (viewModel, settings, _, _) = Create(new AppSettings { Language = "es" });

        viewModel.SelectedLanguage = null!;

        Assert.Equal(0, settings.UpdateCalls);
        Assert.Equal("es", settings.Current.Language);
    }

    [Fact]
    public void Given_ChosenLanguage_When_RestoreDefaults_Then_FollowsWindowsAgain()
    {
        var (viewModel, settings, _, _) = Create(new AppSettings { Language = "en" }, StartupState.Enabled);

        viewModel.RestoreDefaultsCommand.Execute(null);

        Assert.Empty(settings.Current.Language);
    }

    [Fact]
    public void Given_StartupDisabled_When_RestoreDefaults_Then_EnablesIt()
    {
        var (viewModel, settings, startup, _) = Create(new AppSettings { StartWithWindows = false }, StartupState.Disabled);

        viewModel.RestoreDefaultsCommand.Execute(null);

        Assert.Equal(1, startup.EnableCalls);
        Assert.True(settings.Current.StartWithWindows);
    }

    [Fact]
    public void Given_StartupEnabled_When_RestoreDefaults_Then_DoesNotCallEnableOrDisable()
    {
        var (viewModel, _, startup, _) = Create(state: StartupState.Enabled);

        viewModel.RestoreDefaultsCommand.Execute(null);

        Assert.Equal(0, startup.EnableCalls);
        Assert.Equal(0, startup.DisableCalls);
    }

    [Fact]
    public void Given_DisabledByWindows_When_RestoreDefaults_Then_LeavesStartupUntouched()
    {
        var (viewModel, _, startup, option) = Create(state: StartupState.DisabledByWindows);
        var requests = 0;
        option.OpenWindowsStartupSettingsRequested += (_, _) => requests++;

        viewModel.RestoreDefaultsCommand.Execute(null);

        Assert.Equal(0, startup.EnableCalls);
        Assert.Equal(0, startup.DisableCalls);
        Assert.Equal(0, requests);
        Assert.Equal(StartupState.DisabledByWindows, option.State);
    }

    [Fact]
    public void Given_Disposed_When_SettingsOrStartupChange_Then_RaisesNoPropertyChanged()
    {
        var (viewModel, settings, startup, option) = Create(state: StartupState.Disabled);
        viewModel.Dispose();
        var changes = TrackChanges(viewModel);

        settings.Update(s => s with { IconSize = 30 });
        startup.State = StartupState.Enabled;
        option.Refresh();

        Assert.Empty(changes);
    }

    [Fact]
    public void Given_Disposed_When_DisposedAgain_Then_DoesNothing()
    {
        var (viewModel, _, _, _) = Create();
        viewModel.Dispose();

        var exception = Record.Exception(viewModel.Dispose);

        Assert.Null(exception);
    }

    [Fact]
    public void Given_PulseContinuously_When_Set_Then_UpdatesOnlyWhenDifferent()
    {
        var (viewModel, settings, _, _) = Create();
        Assert.False(viewModel.PulseContinuously);

        viewModel.PulseContinuously = false;
        Assert.Equal(0, settings.UpdateCalls);

        viewModel.PulseContinuously = true;
        Assert.Equal(1, settings.UpdateCalls);
        Assert.True(settings.Current.PulseContinuously);
        Assert.True(viewModel.PulseContinuously);
    }

    [Fact]
    public void Given_PulseContinuously_When_Set_Then_RaisesPropertyChanged()
    {
        var (viewModel, _, _, _) = Create();
        var names = TrackChanges(viewModel);

        viewModel.PulseContinuously = true;

        Assert.Contains(string.Empty, names);
    }

    [Fact]
    public void Given_NewViewModel_When_ReadIsHideFromScreenCaptureSupported_Then_DefaultsToTrueAndAcceptsInit()
    {
        var (viewModel, settings, _, option) = Create();
        Assert.True(viewModel.IsHideFromScreenCaptureSupported);

        var unsupported = new SettingsViewModel(settings, option, new FakeSettingsTexts(), "1", _log)
        {
            IsHideFromScreenCaptureSupported = false,
        };

        Assert.False(unsupported.IsHideFromScreenCaptureSupported);
    }

    [Fact]
    public void Given_PulseContinuouslyOn_When_RestoreDefaults_Then_TurnsItOff()
    {
        var (viewModel, settings, _, _) = Create(new AppSettings { PulseContinuously = true }, StartupState.Enabled);

        viewModel.RestoreDefaultsCommand.Execute(null);

        Assert.False(settings.Current.PulseContinuously);
    }
}
