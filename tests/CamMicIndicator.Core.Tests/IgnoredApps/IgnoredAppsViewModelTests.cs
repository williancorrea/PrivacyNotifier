using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.IgnoredApps;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.IgnoredApps;

public sealed class IgnoredAppsViewModelTests
{
    private const string TeamsId = "c:\\apps\\teams.exe";
    private const string ZoomId = "c:\\apps\\zoom.exe";

    private readonly FakeSettingsService _settings = new(new AppSettings());
    private readonly FakeIgnoreAppConfirmation _confirmation = new();
    private readonly FakeExecutablePicker _picker = new();
    private readonly FakeAppInfoResolver _appInfo = new();
    private readonly RecordingDebugLog _log = new();
    private readonly SessionApps _sessionApps = new();

    private static DeviceUsage Usage(string appId, string name) =>
        new(DeviceKind.Camera, appId, name, new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc), "Test", 1);

    private IgnoredAppsViewModel Create() =>
        new(_settings, new IgnoredAppsEditor(_settings, _confirmation, _log), _sessionApps, _picker, _appInfo, _log);

    private static List<string?> TrackChanges(IgnoredAppsViewModel viewModel)
    {
        var names = new List<string?>();
        viewModel.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void Given_NullDependency_When_Constructed_Then_ThrowsArgumentNullException()
    {
        var editor = new IgnoredAppsEditor(_settings, _confirmation, _log);

        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsViewModel(null!, editor, _sessionApps, _picker, _appInfo, _log));
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsViewModel(_settings, null!, _sessionApps, _picker, _appInfo, _log));
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsViewModel(_settings, editor, null!, _picker, _appInfo, _log));
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsViewModel(_settings, editor, _sessionApps, null!, _appInfo, _log));
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsViewModel(_settings, editor, _sessionApps, _picker, null!, _log));
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsViewModel(_settings, editor, _sessionApps, _picker, _appInfo, null!));
    }

    [Fact]
    public void Given_NoApps_When_Created_Then_EverythingIsEmpty()
    {
        var viewModel = Create();

        Assert.Empty(viewModel.Apps);
        Assert.False(viewModel.HasApps);
        Assert.Empty(viewModel.AvailableApps);
        Assert.False(viewModel.HasAvailableApps);
        Assert.Null(viewModel.SelectedAvailableApp);
        Assert.False(viewModel.AddSelectedCommand.CanExecute(null));
    }

    [Fact]
    public void Given_IgnoredApps_When_Created_Then_ExposesThem()
    {
        _settings.Update(s => s with { IgnoredApps = [new IgnoredApp(TeamsId, "Teams")] });

        var viewModel = Create();

        Assert.Single(viewModel.Apps);
        Assert.True(viewModel.HasApps);
    }

    [Fact]
    public void Given_SessionApps_When_Created_Then_OffersOnlyIgnorableAppsNotIgnoredYet()
    {
        _settings.Update(s => s with { IgnoredApps = [new IgnoredApp(TeamsId, "Teams")] });
        _sessionApps.Record([Usage(TeamsId, "Teams"), Usage(ZoomId, "Zoom"), Usage("pid:7", "Unknown")]);

        var viewModel = Create();

        Assert.Equal(ZoomId, Assert.Single(viewModel.AvailableApps).AppId);
        Assert.True(viewModel.HasAvailableApps);
    }

    [Fact]
    public void Given_SelectedApp_When_AddSelectedExecuted_Then_AddsItToTheList()
    {
        _sessionApps.Record([Usage(ZoomId, "Zoom")]);
        var viewModel = Create();
        viewModel.SelectedAvailableApp = Assert.Single(viewModel.AvailableApps);
        Assert.True(viewModel.AddSelectedCommand.CanExecute(null));

        viewModel.AddSelectedCommand.Execute(null);

        Assert.Equal(new IgnoredApp(ZoomId, "Zoom"), Assert.Single(viewModel.Apps));
        Assert.Empty(viewModel.AvailableApps);
        Assert.Null(viewModel.SelectedAvailableApp);
        Assert.False(viewModel.AddSelectedCommand.CanExecute(null));
    }

    [Fact]
    public void Given_SelectionChanges_When_Set_Then_RaisesPropertyAndCanExecuteChanged()
    {
        _sessionApps.Record([Usage(ZoomId, "Zoom")]);
        var viewModel = Create();
        var names = TrackChanges(viewModel);
        var canExecuteChanged = 0;
        viewModel.AddSelectedCommand.CanExecuteChanged += (_, _) => canExecuteChanged++;

        viewModel.SelectedAvailableApp = viewModel.AvailableApps[0];
        viewModel.SelectedAvailableApp = viewModel.AvailableApps[0];

        Assert.Equal([nameof(IgnoredAppsViewModel.SelectedAvailableApp)], names);
        Assert.Equal(1, canExecuteChanged);
    }

    [Fact]
    public void Given_AppIsSelected_When_Refreshed_Then_SelectionIsKeptById()
    {
        _sessionApps.Record([Usage(ZoomId, "Zoom")]);
        var viewModel = Create();
        viewModel.SelectedAvailableApp = viewModel.AvailableApps[0];
        _sessionApps.Record([Usage(TeamsId, "Teams")]);

        viewModel.Refresh();

        Assert.Equal(2, viewModel.AvailableApps.Count);
        Assert.Equal(ZoomId, viewModel.SelectedAvailableApp?.AppId);
    }

    [Fact]
    public void Given_NewSessionApp_When_Refreshed_Then_RaisesHasAvailableApps()
    {
        var viewModel = Create();
        var names = TrackChanges(viewModel);
        _sessionApps.Record([Usage(ZoomId, "Zoom")]);

        viewModel.Refresh();

        Assert.Contains(nameof(IgnoredAppsViewModel.AvailableApps), names);
        Assert.Contains(nameof(IgnoredAppsViewModel.HasAvailableApps), names);
        Assert.True(viewModel.HasAvailableApps);
    }

    [Fact]
    public void Given_IgnoredApp_When_RemoveCommandExecuted_Then_RemovesIt()
    {
        _settings.Update(s => s with { IgnoredApps = [new IgnoredApp(TeamsId, "Teams")] });
        var viewModel = Create();

        viewModel.RemoveCommand.Execute(viewModel.Apps[0]);

        Assert.Empty(viewModel.Apps);
        Assert.False(viewModel.HasApps);
    }

    [Fact]
    public void Given_NullParameter_When_RemoveCommandExecuted_Then_DoesNothing()
    {
        _settings.Update(s => s with { IgnoredApps = [new IgnoredApp(TeamsId, "Teams")] });
        var updates = _settings.UpdateCalls;
        var viewModel = Create();

        viewModel.RemoveCommand.Execute(null);

        Assert.Equal(updates, _settings.UpdateCalls);
        Assert.Single(viewModel.Apps);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_PickerCancelledOrBlank_When_BrowseExecuted_Then_AddsNothing(string? path)
    {
        _picker.Path = path;
        var viewModel = Create();

        viewModel.BrowseCommand.Execute(null);

        Assert.Equal(1, _picker.PickCount);
        Assert.Equal(0, _settings.UpdateCalls);
        Assert.Empty(_appInfo.Calls);
    }

    [Fact]
    public void Given_InvalidPath_When_BrowseExecuted_Then_LogsAndAddsNothing()
    {
        _picker.Path = "c:\\apps\\bad\0name.exe";
        var viewModel = Create();

        viewModel.BrowseCommand.Execute(null);

        Assert.Equal(0, _settings.UpdateCalls);
        Assert.Single(_log.Exceptions);
        Assert.Contains(_log.Messages, m => m.Contains("invalid executable path", StringComparison.Ordinal));
        Assert.Empty(_appInfo.Calls);
    }

    [Fact]
    public void Given_ValidPath_When_BrowseExecuted_Then_AddsTheAppWithItsResolvedName()
    {
        _picker.Path = "C:\\Apps\\Teams.exe";
        _appInfo.SetName(TeamsId, "Microsoft Teams");
        var viewModel = Create();

        viewModel.BrowseCommand.Execute(null);

        Assert.Equal(new IgnoredApp(TeamsId, "Microsoft Teams"), Assert.Single(viewModel.Apps));
        Assert.Equal((TeamsId, (string?)null), Assert.Single(_appInfo.Calls));
    }

    [Fact]
    public void Given_ListChangedElsewhere_When_SettingsChanged_Then_RaisesPropertyChangesAndRefreshes()
    {
        _sessionApps.Record([Usage(ZoomId, "Zoom")]);
        var viewModel = Create();
        var names = TrackChanges(viewModel);

        _settings.Update(s => s with { IgnoredApps = [new IgnoredApp(ZoomId, "Zoom")] });

        Assert.Contains(nameof(IgnoredAppsViewModel.Apps), names);
        Assert.Contains(nameof(IgnoredAppsViewModel.HasApps), names);
        Assert.Empty(viewModel.AvailableApps);
    }

    [Fact]
    public void Given_SameList_When_OtherSettingChanges_Then_RaisesNothing()
    {
        var viewModel = Create();
        var names = TrackChanges(viewModel);

        _settings.Update(s => s with { IconSize = s.IconSize + 1 });

        Assert.Empty(names);
    }

    [Fact]
    public void Given_Disposed_When_SettingsChange_Then_NoLongerFollows()
    {
        var viewModel = Create();
        var names = TrackChanges(viewModel);

        viewModel.Dispose();
        viewModel.Dispose();
        _settings.Update(s => s with { IgnoredApps = [new IgnoredApp(ZoomId, "Zoom")] });

        Assert.Empty(names);
    }
}
