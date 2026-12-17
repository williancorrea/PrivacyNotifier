using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.History;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.History;

public sealed class HistoryViewModelTests
{
    // Local zone is UTC-3, so 2026-12-17 12:00Z is 09:00 on the 17th.
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("Test", TimeSpan.FromHours(-3), "Test", "Test");

    private readonly RecordingDebugLog _log = new();
    private readonly InMemoryUsageHistoryStore _store = new();
    private readonly FakeHistoryDeleteConfirmation _confirmation = new();
    private readonly FakeHistoryTexts _texts = new();
    private readonly ZonedTimeProvider _time = new(Now, Zone);

    private static DateTime Utc(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, DateTimeKind.Utc);

    private static UsageRecord Record(
        string appId,
        string name,
        DateTime start,
        DateTime end,
        DeviceKind kind = DeviceKind.Camera) => new(kind, appId, name, start, end);

    private HistoryViewModel Create(AppSettings? settings = null, params UsageRecord[] records) =>
        CreateWith(new FakeSettingsService(settings ?? AppSettings.Default), records);

    private HistoryViewModel CreateWith(FakeSettingsService settings, params UsageRecord[] records)
    {
        _store.Seed(records);
        return new HistoryViewModel(_store, settings, _texts, _confirmation, _time, _log);
    }

    private static List<string?> TrackChanges(HistoryViewModel viewModel)
    {
        var names = new List<string?>();
        viewModel.PropertyChanged += (_, e) => names.Add(e.PropertyName);
        return names;
    }

    [Fact]
    public void Given_NullArguments_When_Constructing_Then_ThrowsArgumentNullException()
    {
        var settings = new FakeSettingsService(AppSettings.Default);

        Assert.Throws<ArgumentNullException>(() => new HistoryViewModel(null!, settings, _texts, _confirmation, _time, _log));
        Assert.Throws<ArgumentNullException>(() => new HistoryViewModel(_store, null!, _texts, _confirmation, _time, _log));
        Assert.Throws<ArgumentNullException>(() => new HistoryViewModel(_store, settings, null!, _confirmation, _time, _log));
        Assert.Throws<ArgumentNullException>(() => new HistoryViewModel(_store, settings, _texts, null!, _time, _log));
        Assert.Throws<ArgumentNullException>(() => new HistoryViewModel(_store, settings, _texts, _confirmation, null!, _log));
        Assert.Throws<ArgumentNullException>(() => new HistoryViewModel(_store, settings, _texts, _confirmation, _time, null!));
    }

    [Fact]
    public void Given_EmptyStore_When_Created_Then_HasOnlyTheDefaultChoices()
    {
        using var viewModel = Create();

        Assert.False(viewModel.IsHistoryEnabled);
        Assert.Equal(["All days"], viewModel.Days.Select(d => d.Text));
        Assert.Equal(["All devices", "Camera", "Microphone"], viewModel.Devices.Select(d => d.Text));
        Assert.Equal(["All apps"], viewModel.Apps.Select(a => a.Text));
        Assert.Null(viewModel.SelectedDay.Day);
        Assert.Null(viewModel.SelectedDevice.Kind);
        Assert.Null(viewModel.SelectedApp.AppId);
        Assert.Empty(viewModel.Rows);
        Assert.False(viewModel.HasRows);
        Assert.False(viewModel.DeleteAllCommand.CanExecute(null));
    }

    [Fact]
    public void Given_HistoryEnabled_When_Created_Then_IsHistoryEnabledIsTrue()
    {
        using var viewModel = Create(new AppSettings { HistoryEnabled = true });

        Assert.True(viewModel.IsHistoryEnabled);
    }

    [Fact]
    public void Given_Records_When_Created_Then_RowsAreNewestFirstWithFormattedTexts()
    {
        using var viewModel = Create(
            null,
            Record("a", "A", Utc(16, 12), Utc(16, 13), DeviceKind.Microphone),
            Record("b", "B", Utc(17, 11), Utc(17, 11, 30)));

        Assert.True(viewModel.HasRows);
        Assert.True(viewModel.DeleteAllCommand.CanExecute(null));
        Assert.Equal(
            [
                new HistoryRow(DeviceKind.Camera, "Camera", "B", "b", "dt 2026-12-17 08:00", "t 08:30", "dur 1800s"),
                new HistoryRow(DeviceKind.Microphone, "Microphone", "A", "a", "dt 2026-12-16 09:00", "t 10:00", "dur 3600s"),
            ],
            viewModel.Rows);
    }

    [Fact]
    public void Given_RecordsOfTodayAndBefore_When_Created_Then_DaysAreLabelledAndNewestFirst()
    {
        using var viewModel = Create(
            null,
            Record("a", "A", Utc(15, 12), Utc(15, 13)),
            Record("b", "B", Utc(17, 11), Utc(17, 11, 30)),
            Record("c", "C", Utc(17, 9), Utc(17, 10)),
            Record("d", "D", Utc(16, 12), Utc(16, 13)));

        Assert.Equal(["All days", "Today", "day 2026-12-16", "day 2026-12-15"], viewModel.Days.Select(d => d.Text));
        Assert.Equal(new DateOnly(2026, 12, 17), viewModel.Days[1].Day);
    }

    [Fact]
    public void Given_EndOnAnotherLocalDay_When_Created_Then_EndShowsDateAndTime()
    {
        using var viewModel = Create(null, Record("a", "A", Utc(16, 23, 30), Utc(17, 3)));

        var row = Assert.Single(viewModel.Rows);
        Assert.Equal("dt 2026-12-16 20:30", row.Start);
        Assert.Equal("dt 2026-12-17 00:00", row.End);
        Assert.Equal(new DateOnly(2026, 12, 16), viewModel.Days[1].Day);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    public void Given_EndNotAfterStart_When_Created_Then_DurationIsZero(int endOffsetMinutes)
    {
        using var viewModel = Create(null, Record("a", "A", Utc(17, 10), Utc(17, 10).AddMinutes(endOffsetMinutes)));

        Assert.Equal("dur 0s", Assert.Single(viewModel.Rows).Duration);
    }

    [Fact]
    public void Given_RecordsOlderThanRetention_When_Created_Then_AreHidden()
    {
        using var viewModel = Create(
            new AppSettings { HistoryRetentionDays = 7 },
            Record("old", "Old", Utc(1, 10), Utc(1, 11)),
            Record("edge", "Edge", Utc(10, 11), Utc(10, 12)),
            Record("new", "New", Utc(16, 10), Utc(16, 11)));

        Assert.Equal(["New", "Edge"], viewModel.Rows.Select(r => r.AppName));
        Assert.DoesNotContain(viewModel.Apps, a => a.AppId == "old");
    }

    [Fact]
    public void Given_RecordsOfSeveralApps_When_Created_Then_AppsAreSortedWithTheLatestNameAndGroupedIgnoringCase()
    {
        using var viewModel = Create(
            null,
            Record("C:\\Z.exe", "Zoom", Utc(10, 10), Utc(10, 11)),
            Record("c:\\a.exe", "Old name", Utc(11, 10), Utc(11, 11)),
            Record("C:\\A.exe", "new name", Utc(12, 10), Utc(12, 11)));

        Assert.Equal(["All apps", "new name", "Zoom"], viewModel.Apps.Select(a => a.Text));
        Assert.Equal("C:\\A.exe", viewModel.Apps[1].AppId);
    }

    [Fact]
    public void Given_Records_When_FilterByDay_Then_ShowsOnlyThatDay()
    {
        using var viewModel = Create(
            null,
            Record("a", "A", Utc(16, 12), Utc(16, 13)),
            Record("b", "B", Utc(17, 11), Utc(17, 12)));
        var names = TrackChanges(viewModel);

        viewModel.SelectedDay = viewModel.Days[2];

        Assert.Equal(["A"], viewModel.Rows.Select(r => r.AppName));
        Assert.Contains(nameof(HistoryViewModel.Rows), names);
        Assert.Contains(nameof(HistoryViewModel.HasRows), names);
    }

    [Fact]
    public void Given_Records_When_FilterByDevice_Then_ShowsOnlyThatDevice()
    {
        using var viewModel = Create(
            null,
            Record("a", "A", Utc(16, 12), Utc(16, 13), DeviceKind.Camera),
            Record("b", "B", Utc(17, 11), Utc(17, 12), DeviceKind.Microphone));

        viewModel.SelectedDevice = viewModel.Devices[2];

        Assert.Equal(["B"], viewModel.Rows.Select(r => r.AppName));
    }

    [Fact]
    public void Given_Records_When_FilterByApp_Then_ShowsOnlyThatAppIgnoringCase()
    {
        using var viewModel = Create(
            null,
            Record("C:\\A.exe", "A", Utc(16, 12), Utc(16, 13)),
            Record("c:\\a.exe", "A", Utc(17, 11), Utc(17, 12)),
            Record("b", "B", Utc(17, 9), Utc(17, 10)));

        viewModel.SelectedApp = viewModel.Apps[1];

        Assert.Equal(2, viewModel.Rows.Count);
        Assert.All(viewModel.Rows, r => Assert.Equal("A", r.AppName));
    }

    [Fact]
    public void Given_Records_When_FiltersChanged_Then_RaisesTheirOwnPropertyNames()
    {
        using var viewModel = Create(
            null,
            Record("a", "A", Utc(17, 9), Utc(17, 10), DeviceKind.Camera),
            Record("b", "B", Utc(16, 9), Utc(16, 10), DeviceKind.Microphone));
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        viewModel.SelectedDay = viewModel.Days[1];
        viewModel.SelectedDevice = viewModel.Devices[1];
        viewModel.SelectedApp = viewModel.Apps[1];

        Assert.Contains(nameof(HistoryViewModel.SelectedDay), raised);
        Assert.Contains(nameof(HistoryViewModel.SelectedDevice), raised);
        Assert.Contains(nameof(HistoryViewModel.SelectedApp), raised);
        Assert.DoesNotContain("SetFilter", raised);
    }

    [Fact]
    public void Given_Records_When_FiltersCombined_Then_AllMustMatch()
    {
        using var viewModel = Create(
            null,
            Record("a", "A", Utc(17, 9), Utc(17, 10), DeviceKind.Camera),
            Record("a", "A", Utc(17, 10), Utc(17, 11), DeviceKind.Microphone),
            Record("b", "B", Utc(17, 11), Utc(17, 12), DeviceKind.Camera),
            Record("a", "A", Utc(16, 9), Utc(16, 10), DeviceKind.Camera));

        viewModel.SelectedDay = viewModel.Days[1];
        viewModel.SelectedDevice = viewModel.Devices[1];
        viewModel.SelectedApp = viewModel.Apps.Single(a => a.AppId == "a");

        var row = Assert.Single(viewModel.Rows);
        Assert.Equal("dt 2026-12-17 06:00", row.Start);
    }

    [Fact]
    public void Given_NullOrSameChoice_When_SetFilters_Then_IsIgnored()
    {
        using var viewModel = Create(null, Record("a", "A", Utc(17, 9), Utc(17, 10)));
        var names = TrackChanges(viewModel);

        viewModel.SelectedDay = null!;
        viewModel.SelectedDevice = null!;
        viewModel.SelectedApp = null!;
        viewModel.SelectedDay = viewModel.SelectedDay;

        Assert.Empty(names);
        Assert.Null(viewModel.SelectedDay.Day);
    }

    [Fact]
    public void Given_ChosenFilters_When_RefreshWithMoreRecords_Then_KeepsTheChoices()
    {
        using var viewModel = Create(
            null,
            Record("a", "A", Utc(16, 12), Utc(16, 13)),
            Record("b", "B", Utc(17, 9), Utc(17, 10)));
        viewModel.SelectedDay = viewModel.Days[2];
        viewModel.SelectedApp = viewModel.Apps.Single(a => a.AppId == "a");
        _store.Seed(Record("a", "A", Utc(16, 14), Utc(16, 15)));

        viewModel.Refresh();

        Assert.Equal(new DateOnly(2026, 12, 16), viewModel.SelectedDay.Day);
        Assert.Equal("a", viewModel.SelectedApp.AppId);
        Assert.Equal(2, viewModel.Rows.Count);
    }

    [Fact]
    public void Given_ChosenFilters_When_RefreshAfterRecordsDisappear_Then_GoesBackToEveryDayAndApp()
    {
        using var viewModel = Create(null, Record("a", "A", Utc(16, 12), Utc(16, 13)));
        viewModel.SelectedDay = viewModel.Days[1];
        viewModel.SelectedApp = viewModel.Apps[1];
        _store.DeleteAll();
        _store.Seed(Record("b", "B", Utc(17, 9), Utc(17, 10)));

        viewModel.Refresh();

        Assert.Null(viewModel.SelectedDay.Day);
        Assert.Null(viewModel.SelectedApp.AppId);
        Assert.Equal(["B"], viewModel.Rows.Select(r => r.AppName));
    }

    [Fact]
    public void Given_Records_When_DeleteAllConfirmed_Then_DeletesAndRefreshes()
    {
        using var viewModel = Create(null, Record("a", "A", Utc(17, 9), Utc(17, 10)));
        var notifications = 0;
        viewModel.DeleteAllCommand.CanExecuteChanged += (_, _) => notifications++;

        viewModel.DeleteAllCommand.Execute(null);

        Assert.Equal(1, _store.DeleteAllCalls);
        Assert.Empty(viewModel.Rows);
        Assert.False(viewModel.DeleteAllCommand.CanExecute(null));
        Assert.Equal(1, notifications);
        Assert.Contains(_log.Messages, m => m == "Delete history requested from the history window; deleted=True.");
    }

    [Fact]
    public void Given_Records_When_DeleteAllDeclined_Then_KeepsEverything()
    {
        _confirmation.DeleteAllAnswer = false;
        using var viewModel = Create(null, Record("a", "A", Utc(17, 9), Utc(17, 10)));

        viewModel.DeleteAllCommand.Execute(null);

        Assert.Equal(1, _confirmation.DeleteAllAsked);
        Assert.Equal(0, _store.DeleteAllCalls);
        Assert.Single(viewModel.Rows);
    }

    [Fact]
    public void Given_DeleteFails_When_DeleteAllConfirmed_Then_LogsFalseAndKeepsRows()
    {
        _store.DeleteAllResult = false;
        using var viewModel = Create(null, Record("a", "A", Utc(17, 9), Utc(17, 10)));

        viewModel.DeleteAllCommand.Execute(null);

        Assert.Single(viewModel.Rows);
        Assert.Contains(_log.Messages, m => m.EndsWith("deleted=False.", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_SettingsChanges_When_EnabledChanges_Then_NotifiesOnlyThatProperty()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = CreateWith(settings);
        var names = TrackChanges(viewModel);

        settings.Update(s => s with { HistoryEnabled = true });
        settings.Update(s => s with { IconSize = 50 });

        Assert.Equal([nameof(HistoryViewModel.IsHistoryEnabled)], names);
        Assert.Equal(1, _store.ReadAllCalls);
    }

    [Fact]
    public void Given_RetentionChange_When_SettingsChange_Then_RefreshesAndHidesOldRecords()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        using var viewModel = CreateWith(
            settings,
            Record("old", "Old", Utc(1, 10), Utc(1, 11)),
            Record("new", "New", Utc(16, 10), Utc(16, 11)));
        Assert.Equal(2, viewModel.Rows.Count);

        settings.Update(s => s with { HistoryRetentionDays = 7 });

        Assert.Equal(["New"], viewModel.Rows.Select(r => r.AppName));
        Assert.Equal(2, _store.ReadAllCalls);
    }

    [Fact]
    public void Given_Disposed_When_SettingsChange_Then_IsNotNotifiedAndDisposeTwiceIsSafe()
    {
        var settings = new FakeSettingsService(AppSettings.Default);
        var viewModel = CreateWith(settings);
        var names = TrackChanges(viewModel);

        viewModel.Dispose();
        viewModel.Dispose();
        settings.Update(s => s with { HistoryEnabled = true, HistoryRetentionDays = 7 });

        Assert.Empty(names);
        Assert.Equal(1, _store.ReadAllCalls);
    }
}
