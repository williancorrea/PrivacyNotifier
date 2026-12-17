using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.History;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.History;

public sealed class HistorySettingsViewModelTests
{
    private readonly RecordingDebugLog _log = new();
    private readonly InMemoryUsageHistoryStore _store = new();
    private readonly FakeHistoryDeleteConfirmation _confirmation = new();
    private readonly FakeHistoryTexts _texts = new();

    private static UsageRecord Stored() =>
        new(DeviceKind.Camera, "a", "A", new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 1, 11, 0, 0, DateTimeKind.Utc));

    private HistorySettingsViewModel Create(FakeSettingsService settings) => new(settings, _store, _texts, _confirmation, _log);

    private static List<string?> TrackChanges(HistorySettingsViewModel viewModel)
    {
        var names = new List<string?>();
        viewModel.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void Given_NullArguments_When_Constructing_Then_ThrowsArgumentNullException()
    {
        var settings = new FakeSettingsService(AppSettings.Default);

        Assert.Throws<ArgumentNullException>(() => new HistorySettingsViewModel(null!, _store, _texts, _confirmation, _log));
        Assert.Throws<ArgumentNullException>(() => new HistorySettingsViewModel(settings, null!, _texts, _confirmation, _log));
        Assert.Throws<ArgumentNullException>(() => new HistorySettingsViewModel(settings, _store, null!, _confirmation, _log));
        Assert.Throws<ArgumentNullException>(() => new HistorySettingsViewModel(settings, _store, _texts, null!, _log));
        Assert.Throws<ArgumentNullException>(() => new HistorySettingsViewModel(settings, _store, _texts, _confirmation, null!));
    }

    [Fact]
    public void Given_Defaults_When_Created_Then_IsOffWith30DaysAndThreeOptions()
    {
        using var viewModel = Create(new FakeSettingsService(AppSettings.Default));

        Assert.False(viewModel.IsHistoryEnabled);
        Assert.Equal([7, 30, 90], viewModel.RetentionOptions.Select(o => o.Days));
        Assert.Equal(["7 days", "30 days", "90 days"], viewModel.RetentionOptions.Select(o => o.Text));
        Assert.Equal(30, viewModel.SelectedRetention.Days);
        Assert.False(viewModel.DeleteAllCommand.CanExecute(null));
    }

    [Fact]
    public void Given_HistoryOff_When_Enable_Then_UpdatesSettingsWithoutAsking()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = Create(settings);

        viewModel.IsHistoryEnabled = true;

        Assert.True(settings.Current.HistoryEnabled);
        Assert.True(viewModel.IsHistoryEnabled);
        Assert.Equal(0, _confirmation.DeleteOnDisableAsked);
    }

    [Fact]
    public void Given_SameValue_When_SetIsHistoryEnabled_Then_DoesNotUpdate()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = Create(settings);

        viewModel.IsHistoryEnabled = false;

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_NoRecords_When_Disable_Then_DoesNotAsk()
    {
        var settings = new FakeSettingsService(new AppSettings { HistoryEnabled = true });
        using var viewModel = Create(settings);

        viewModel.IsHistoryEnabled = false;

        Assert.False(settings.Current.HistoryEnabled);
        Assert.Equal(0, _confirmation.DeleteOnDisableAsked);
        Assert.Equal(0, _store.DeleteAllCalls);
    }

    [Fact]
    public void Given_RecordsAndYes_When_Disable_Then_DeletesHistory()
    {
        var settings = new FakeSettingsService(new AppSettings { HistoryEnabled = true });
        _store.Seed(Stored());
        using var viewModel = Create(settings);

        viewModel.IsHistoryEnabled = false;

        Assert.False(settings.Current.HistoryEnabled);
        Assert.Equal(1, _confirmation.DeleteOnDisableAsked);
        Assert.Equal(1, _store.DeleteAllCalls);
        Assert.Empty(_store.Records);
        Assert.Contains(_log.Messages, m => m == "History turned off and deleted=True.");
    }

    [Fact]
    public void Given_RecordsAndNo_When_Disable_Then_KeepsHistory()
    {
        var settings = new FakeSettingsService(new AppSettings { HistoryEnabled = true });
        _store.Seed(Stored());
        _confirmation.DeleteOnDisableAnswer = false;
        using var viewModel = Create(settings);

        viewModel.IsHistoryEnabled = false;

        Assert.False(settings.Current.HistoryEnabled);
        Assert.Equal(1, _confirmation.DeleteOnDisableAsked);
        Assert.Equal(0, _store.DeleteAllCalls);
        Assert.Single(_store.Records);
    }

    [Fact]
    public void Given_RetentionNotInTheList_When_ReadSelectedRetention_Then_FallsBackToDefault()
    {
        using var viewModel = Create(new FakeSettingsService(new AppSettings { HistoryRetentionDays = 45 }));

        Assert.Equal(HistoryRetention.DefaultDays, viewModel.SelectedRetention.Days);
    }

    [Fact]
    public void Given_90Days_When_ReadSelectedRetention_Then_ReturnsThatOption()
    {
        using var viewModel = Create(new FakeSettingsService(new AppSettings { HistoryRetentionDays = 90 }));

        Assert.Equal("90 days", viewModel.SelectedRetention.Text);
    }

    [Fact]
    public void Given_NullOption_When_SetSelectedRetention_Then_IgnoresIt()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = Create(settings);

        viewModel.SelectedRetention = null!;

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_SameOption_When_SetSelectedRetention_Then_DoesNotUpdate()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = Create(settings);

        viewModel.SelectedRetention = viewModel.RetentionOptions[1];

        Assert.Equal(0, settings.UpdateCalls);
    }

    [Fact]
    public void Given_OtherOption_When_SetSelectedRetention_Then_UpdatesSettingsAndNotifies()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = Create(settings);
        var names = TrackChanges(viewModel);

        viewModel.SelectedRetention = viewModel.RetentionOptions[0];

        Assert.Equal(7, settings.Current.HistoryRetentionDays);
        Assert.Equal(7, viewModel.SelectedRetention.Days);
        Assert.Equal([nameof(HistorySettingsViewModel.SelectedRetention)], names);
    }

    [Fact]
    public void Given_EnabledChanged_When_SettingsChange_Then_NotifiesIsHistoryEnabledOnly()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = Create(settings);
        var names = TrackChanges(viewModel);

        settings.Update(s => s with { HistoryEnabled = true });
        settings.Update(s => s with { IconSize = 50 });

        Assert.Equal([nameof(HistorySettingsViewModel.IsHistoryEnabled)], names);
    }

    [Fact]
    public void Given_Subscriber_When_OpenHistoryCommandExecuted_Then_RaisesEvent()
    {
        using var viewModel = Create(new FakeSettingsService(AppSettings.Default));
        object? sender = null;
        viewModel.OpenHistoryRequested += (s, _) => sender = s;

        viewModel.OpenHistoryCommand.Execute(null);

        Assert.Same(viewModel, sender);
    }

    [Fact]
    public void Given_NoSubscriber_When_OpenHistoryCommandExecuted_Then_DoesNotThrow()
    {
        using var viewModel = Create(new FakeSettingsService(AppSettings.Default));

        var exception = Record.Exception(() => viewModel.OpenHistoryCommand.Execute(null));

        Assert.Null(exception);
    }

    [Fact]
    public void Given_StoreChanges_When_Refresh_Then_DeleteCommandCanExecuteFollowsAndNotifies()
    {
        using var viewModel = Create(new FakeSettingsService(AppSettings.Default));
        var notifications = 0;
        viewModel.DeleteAllCommand.CanExecuteChanged += (_, _) => notifications++;
        Assert.False(viewModel.DeleteAllCommand.CanExecute(null));

        _store.Seed(Stored());
        viewModel.Refresh();

        Assert.True(viewModel.DeleteAllCommand.CanExecute(null));
        Assert.Equal(1, notifications);
    }

    [Fact]
    public void Given_Confirmed_When_DeleteAllExecuted_Then_DeletesAndRefreshes()
    {
        _store.Seed(Stored());
        using var viewModel = Create(new FakeSettingsService(AppSettings.Default));
        var notifications = 0;
        viewModel.DeleteAllCommand.CanExecuteChanged += (_, _) => notifications++;

        viewModel.DeleteAllCommand.Execute(null);

        Assert.Equal(1, _store.DeleteAllCalls);
        Assert.False(viewModel.DeleteAllCommand.CanExecute(null));
        Assert.Equal(1, notifications);
        Assert.Contains(_log.Messages, m => m == "Delete history requested from the settings window; deleted=True.");
    }

    [Fact]
    public void Given_Declined_When_DeleteAllExecuted_Then_KeepsHistory()
    {
        _store.Seed(Stored());
        _confirmation.DeleteAllAnswer = false;
        using var viewModel = Create(new FakeSettingsService(AppSettings.Default));

        viewModel.DeleteAllCommand.Execute(null);

        Assert.Equal(1, _confirmation.DeleteAllAsked);
        Assert.Equal(0, _store.DeleteAllCalls);
        Assert.Single(_store.Records);
    }

    [Fact]
    public void Given_Disposed_When_SettingsChange_Then_DoesNotNotify()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        var viewModel = Create(settings);
        var names = TrackChanges(viewModel);

        viewModel.Dispose();
        viewModel.Dispose();
        settings.Update(s => s with { HistoryEnabled = true, HistoryRetentionDays = 7 });

        Assert.Empty(names);
    }

    [Fact]
    public void Given_RetentionChanged_When_SettingsChangeFromElsewhere_Then_NotifiesSelectedRetention()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = Create(settings);
        var names = TrackChanges(viewModel);

        settings.Update(s => s with { HistoryRetentionDays = 90 });

        Assert.Equal([nameof(HistorySettingsViewModel.SelectedRetention)], names);
    }
}
