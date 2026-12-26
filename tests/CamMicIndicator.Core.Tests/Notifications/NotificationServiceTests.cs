using System.Text.RegularExpressions;
using CamMicIndicator.Core.Aggregation;
using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Notifications;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Notifications;

public sealed class NotificationServiceTests : IDisposable
{
    private const string TeamsId = "c:\\apps\\teams.exe";
    private const string ZoomId = "c:\\apps\\zoom.exe";

    private static readonly DateTimeOffset Start = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Window = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan CameraReportDelay = TimeSpan.FromMilliseconds(300);

    private readonly FakeSettingsService _settings = new(new AppSettings { NotifyOnStart = true, NotifyOnStop = false });
    private readonly FakeToastPresenter _presenter = new();
    private readonly FakeNotificationTexts _texts = new();
    private readonly RecordingDebugLog _log = new();
    private readonly TickableTimeProvider _time = new(Start);
    private readonly List<NotificationService> _services = [];

    public void Dispose()
    {
        foreach (var service in _services)
        {
            service.Dispose();
        }
    }

    // ---- Constructor ----

    [Theory]
    [InlineData("settings")]
    [InlineData("presenter")]
    [InlineData("texts")]
    [InlineData("log")]
    [InlineData("time")]
    public void Given_NullDependency_When_Constructing_Then_ThrowsArgumentNullException(string parameter)
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new NotificationService(
            parameter == "settings" ? null! : _settings,
            parameter == "presenter" ? null! : _presenter,
            parameter == "texts" ? null! : _texts,
            parameter == "log" ? null! : _log,
            parameter == "time" ? null! : _time,
            true,
            Window,
            Quiet,
            TimeSpan.Zero));

        Assert.Equal(parameter, exception.ParamName);
    }

    [Fact]
    public void Given_NegativeGroupWindow_When_Constructing_Then_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(group: TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void Given_NegativeQuietPeriod_When_Constructing_Then_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(quiet: TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void Given_NegativeLogonSettleTime_When_Constructing_Then_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(settle: TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void Given_ZeroWindowAndQuietPeriod_When_Constructing_Then_DoesNotThrow()
    {
        var service = Create(group: TimeSpan.Zero, quiet: TimeSpan.Zero);

        Assert.NotNull(service);
    }

    [Fact]
    public void Given_DefaultValues_When_Reading_Then_MatchTheSpecification()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(500), NotificationService.DefaultGroupWindow);
        Assert.Equal(TimeSpan.FromSeconds(15), NotificationService.DefaultQuietPeriod);
        Assert.Equal(TimeSpan.FromSeconds(2), NotificationService.DefaultLogonSettleTime);
    }

    [Fact]
    public void Given_Service_When_NullChange_Then_ThrowsArgumentNullException()
    {
        var service = Create();

        Assert.Throws<ArgumentNullException>(() => service.OnStateChanged(null!));
    }

    [Fact]
    public void Given_Service_When_SettingIsPaused_Then_GetterReturnsTheValue()
    {
        var service = Create();

        Assert.False(service.IsPaused);
        service.IsPaused = true;
        Assert.True(service.IsPaused);
        service.IsPaused = false;
        Assert.False(service.IsPaused);
    }

    // ---- N1: start toast ----

    [Fact]
    public void Given_CameraStarts_When_WindowNotElapsed_Then_NoToast()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window - TimeSpan.FromMilliseconds(1));

        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_CameraStarts_When_WindowElapsed_Then_ShowsStartToast()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal("started:Camera:Teams", toast.Text);
        Assert.Equal(NotificationService.TagFor(TeamsId), toast.Tag);
        Assert.Equal("ms-settings:privacy-webcam", toast.LaunchUri);
        Assert.Equal("privacy", toast.ButtonText);
    }

    [Fact]
    public void Given_MicrophoneStarts_When_WindowElapsed_Then_ToastOpensMicrophonePage()
    {
        var service = Create();

        service.OnStateChanged(Started(Mic()));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal("started:Microphone:Teams", toast.Text);
        Assert.Equal("ms-settings:privacy-microphone", toast.LaunchUri);
    }

    // ---- N2: grouping ----

    [Fact]
    public void Given_CameraAndMicrophoneInOneEvent_When_WindowElapsed_Then_OneBothToast()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam(), Mic()));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal("started:Both:Teams", toast.Text);
        Assert.Equal("ms-settings:privacy-webcam", toast.LaunchUri);
    }

    [Fact]
    public void Given_CameraThenMicrophoneInsideWindow_When_WindowElapsed_Then_OneBothToast()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _time.Advance(TimeSpan.FromMilliseconds(200));
        service.OnStateChanged(Started(Mic()));
        _time.Advance(TimeSpan.FromMilliseconds(300));

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal("started:Both:Teams", toast.Text);
    }

    [Fact]
    public void Given_TwoDifferentApps_When_WindowElapsed_Then_TwoToasts()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam(), Cam(ZoomId, "Zoom")));
        _time.Advance(Window);

        Assert.Equal(2, _presenter.Shown.Count);
        Assert.Contains(_presenter.Shown, t => t.Text == "started:Camera:Teams");
        Assert.Contains(_presenter.Shown, t => t.Text == "started:Camera:Zoom");
        Assert.NotEqual(_presenter.Shown[0].Tag, _presenter.Shown[1].Tag);
    }

    [Fact]
    public void Given_SecondDeviceAfterWindow_When_WindowElapses_Then_SeparateToasts()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);
        service.OnStateChanged(Started(Mic()));
        _time.Advance(Window);

        Assert.Equal(["started:Camera:Teams", "started:Microphone:Teams"], _presenter.Shown.Select(t => t.Text));
    }

    // ---- Settings and pause ----

    [Fact]
    public void Given_NotifyOnStartOff_When_WindowElapsed_Then_NoToastAndLogged()
    {
        _settings.Update(s => s with { NotifyOnStart = false });
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("off in the settings", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_NotifyOnStartTurnedOffBeforeFlush_When_WindowElapsed_Then_NoToast()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _settings.Update(s => s with { NotifyOnStart = false });
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_NotifyOnStartTurnedOnBeforeFlush_When_WindowElapsed_Then_ShowsToast()
    {
        _settings.Update(s => s with { NotifyOnStart = false });
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _settings.Update(s => s with { NotifyOnStart = true });
        _time.Advance(Window);

        Assert.Single(_presenter.Shown);
    }

    // N5: pause
    [Fact]
    public void Given_Paused_When_WindowElapsed_Then_ToastDroppedAndLogged()
    {
        var service = Create();
        service.IsPaused = true;

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("paused", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_PausedThenResumed_When_PausedToastDue_Then_NotShownLater()
    {
        var service = Create();
        service.IsPaused = true;

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);
        service.IsPaused = false;
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_PausedAndNotifyOnStop_When_StopToastDue_Then_Dropped()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();
        service.IsPaused = true;

        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("stop toast", StringComparison.Ordinal) && m.Contains("paused", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_PackagedApp_When_StartToastDue_Then_ToastCarriesAppIdAndPackageFamilyName()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam() with { PackageFamilyName = "Contoso.Teams_abc123" }));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal(TeamsId, toast.AppId);
        Assert.Equal("Contoso.Teams_abc123", toast.PackageFamilyName);
    }

    [Fact]
    public void Given_UnpackagedApp_When_StartToastDue_Then_ToastCarriesAppIdWithoutPackage()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal(TeamsId, toast.AppId);
        Assert.Null(toast.PackageFamilyName);
    }

    [Fact]
    public void Given_PackagedApp_When_StopToastDue_Then_ToastCarriesAppIdAndPackageFamilyName()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();

        service.OnStateChanged(Stopped(Cam() with { PackageFamilyName = "Contoso.Teams_abc123" }));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal(TeamsId, toast.AppId);
        Assert.Equal("Contoso.Teams_abc123", toast.PackageFamilyName);
    }

    [Fact]
    public void Given_UnpackagedApp_When_StopToastDue_Then_ToastCarriesAppIdWithoutPackage()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();

        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal(TeamsId, toast.AppId);
        Assert.Null(toast.PackageFamilyName);
    }

    [Fact]
    public void Given_ToastMessageWithoutAppFields_When_Created_Then_AppIdAndPackageAreNull()
    {
        var message = new ToastMessage("tag", "text", "ms-settings:privacy-webcam", "button");

        Assert.Null(message.AppId);
        Assert.Null(message.PackageFamilyName);
    }

    // ---- Initial event ----

    [Fact]
    public void Given_InitialEventAtLogon_When_UsagesStarted_Then_NoToastAndLogged()
    {
        var service = Create(notifyInitialUsages: false);

        service.OnStateChanged(Started(isInitial: true, Cam()));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Empty(_time.Timers);
        Assert.Contains(_log.Messages, m => m.Contains("at logon", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_InitialEventAtLogon_When_NothingStarted_Then_NothingLogged()
    {
        var service = Create(notifyInitialUsages: false);

        service.OnStateChanged(Change(isInitial: true));

        Assert.Empty(_log.Messages);
        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_InitialEventOpenedByUser_When_UsagesStarted_Then_ShowsToast()
    {
        var service = Create(notifyInitialUsages: true);

        service.OnStateChanged(Started(isInitial: true, Cam()));
        _time.Advance(Window);

        Assert.Single(_presenter.Shown);
    }

    [Fact]
    public void Given_AutostartMode_When_LaterEventStarts_Then_ShowsToast()
    {
        var service = Create(notifyInitialUsages: false);

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Single(_presenter.Shown);
    }

    [Fact]
    public void Given_EmptyInitialEventAtLogon_When_CameraStartsRightAfter_Then_NoToastAndLogged()
    {
        var service = Create(notifyInitialUsages: false, settle: Settle);

        service.OnStateChanged(Change(isInitial: true));
        _time.Advance(CameraReportDelay);
        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Empty(_time.Timers);
        Assert.Contains(_log.Messages, m => m.Contains("in progress at logon, no toast", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_MicrophoneInInitialEventAtLogon_When_CameraStartsWithinSettleTime_Then_NoToast()
    {
        var service = Create(notifyInitialUsages: false, settle: Settle);

        service.OnStateChanged(Started(isInitial: true, Mic()));
        _time.Advance(CameraReportDelay);
        service.OnStateChanged(Change(started: [Cam()], active: [Cam(), Mic()]));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 1)]
    public void Given_LogonSettleTime_When_StartArrivesAtItsBoundary_Then_ToastsOnlyFromTheEnd(int offsetMilliseconds, int expectedToasts)
    {
        var service = Create(notifyInitialUsages: false, settle: Settle);
        service.OnStateChanged(Change(isInitial: true));
        _time.Advance(Settle + TimeSpan.FromMilliseconds(offsetMilliseconds));

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Equal(expectedToasts, _presenter.Shown.Count);
    }

    [Fact]
    public void Given_InitialEventAtLogon_When_CameraStartsAfterSettleTime_Then_ShowsToast()
    {
        var service = Create(notifyInitialUsages: false, settle: Settle);
        service.OnStateChanged(Change(isInitial: true));
        _time.Advance(TimeSpan.FromSeconds(10));

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Equal("started:Camera:Teams", Assert.Single(_presenter.Shown).Text);
    }

    [Fact]
    public void Given_EmptyInitialEventOpenedByUser_When_CameraStartsRightAfter_Then_ShowsToast()
    {
        var service = Create(notifyInitialUsages: true, settle: Settle);

        service.OnStateChanged(Change(isInitial: true));
        _time.Advance(CameraReportDelay);
        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Single(_presenter.Shown);
    }

    [Fact]
    public void Given_InitialEventAtLogon_When_EventWithoutStartsWithinSettleTime_Then_NothingLogged()
    {
        var service = Create(notifyInitialUsages: false, settle: Settle);
        service.OnStateChanged(Change(isInitial: true));
        _time.Advance(CameraReportDelay);

        service.OnStateChanged(Change());

        Assert.Empty(_log.Messages);
    }

    [Fact]
    public void Given_NotifyOnStopOn_When_DeviceStopsWithinSettleTime_Then_ShowsStopToast()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create(notifyInitialUsages: false, settle: Settle);
        service.OnStateChanged(Started(isInitial: true, Cam()));
        _time.Advance(CameraReportDelay);

        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Window);

        Assert.Equal("stopped:Camera:Teams", Assert.Single(_presenter.Shown).Text);
    }

    [Fact]
    public void Given_UsageSuppressedAtLogon_When_StartsAgainAfterQuietPeriod_Then_ShowsToast()
    {
        var service = Create(notifyInitialUsages: false, settle: Settle);
        service.OnStateChanged(Change(isInitial: true));
        _time.Advance(CameraReportDelay);
        service.OnStateChanged(Started(Cam()));
        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Quiet);

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Equal("started:Camera:Teams", Assert.Single(_presenter.Shown).Text);
    }

    // ---- Stop: toast removal ----

    [Fact]
    public void Given_AppReleasesEveryDevice_When_Stopped_Then_RemovesToastImmediately()
    {
        var service = Create();

        service.OnStateChanged(Stopped(Cam()));

        Assert.Equal([NotificationService.TagFor(TeamsId)], _presenter.Removed);
    }

    [Fact]
    public void Given_OnlyOtherAppActive_When_Stopped_Then_RemovesToast()
    {
        var service = Create();

        service.OnStateChanged(Change(stopped: [Cam()], active: [Cam(ZoomId, "Zoom")]));

        Assert.Equal([NotificationService.TagFor(TeamsId)], _presenter.Removed);
    }

    [Fact]
    public void Given_OtherDeviceOfSameAppStillActive_When_Stopped_Then_DoesNotRemoveToast()
    {
        var service = Create();

        service.OnStateChanged(Change(stopped: [Cam()], active: [Mic()]));

        Assert.Empty(_presenter.Removed);
    }

    // N3: no stop toast
    [Fact]
    public void Given_NotifyOnStopOff_When_Stopped_Then_NoStopToast()
    {
        var service = Create();

        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(TimeSpan.FromSeconds(2));

        Assert.Empty(_presenter.Shown);
        Assert.Empty(_time.Timers);
    }

    // N4: stop toast
    [Fact]
    public void Given_NotifyOnStopOn_When_WindowElapsed_Then_ShowsStopToastWithoutButton()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();

        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Window - TimeSpan.FromMilliseconds(1));
        Assert.Empty(_presenter.Shown);
        _time.Advance(TimeSpan.FromMilliseconds(1));

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal("stopped:Camera:Teams", toast.Text);
        Assert.Equal(NotificationService.TagFor(TeamsId), toast.Tag);
        Assert.Equal("ms-settings:privacy-webcam", toast.LaunchUri);
        Assert.Null(toast.ButtonText);
        Assert.Equal(["remove:" + toast.Tag, "show:" + toast.Tag], _presenter.Calls);
    }

    [Fact]
    public void Given_NotifyOnStopOn_When_CameraAndMicrophoneStop_Then_OneBothToast()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();

        service.OnStateChanged(Stopped(Cam()));
        service.OnStateChanged(Stopped(Mic()));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal("stopped:Both:Teams", toast.Text);
    }

    [Fact]
    public void Given_NotifyOnStopTurnedOffBeforeFlush_When_WindowElapsed_Then_NoStopToast()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();

        service.OnStateChanged(Stopped(Cam()));
        _settings.Update(s => s with { NotifyOnStop = false });
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("stop toast", StringComparison.Ordinal) && m.Contains("off in the settings", StringComparison.Ordinal));
    }

    // ---- Quiet period ----

    [Fact]
    public void Given_DeviceStoppedRecently_When_StartsAgainInsideQuietPeriod_Then_NoToastAndLogged()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);
        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(TimeSpan.FromSeconds(5));

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Single(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("quiet period", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_DeviceStoppedRecently_When_StartsAgainAfterQuietPeriod_Then_ShowsToastAgain()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);
        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Quiet);

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Equal(2, _presenter.Shown.Count);
    }

    [Fact]
    public void Given_DeviceStoppedJustBeforeQuietPeriodEnds_When_StartsAgain_Then_NoToast()
    {
        var service = Create();
        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Quiet - TimeSpan.FromMilliseconds(1));

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_OtherDeviceOfSameApp_When_StartsInsideQuietPeriod_Then_ShowsToast()
    {
        var service = Create();
        service.OnStateChanged(Stopped(Cam()));

        service.OnStateChanged(Started(Mic()));
        _time.Advance(Window);

        Assert.Equal("started:Microphone:Teams", Assert.Single(_presenter.Shown).Text);
    }

    [Fact]
    public void Given_PendingStopToast_When_DeviceRestartsBeforeWindowEnds_Then_StopToastCancelled()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();
        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(TimeSpan.FromMilliseconds(100));

        service.OnStateChanged(Started(Cam()));
        _time.Advance(TimeSpan.FromSeconds(2));

        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_PendingStopOfTwoDevices_When_OneRestarts_Then_OtherStopToastStillShows()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();
        service.OnStateChanged(Stopped(Cam(), Mic()));
        _time.Advance(TimeSpan.FromMilliseconds(100));

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Equal("stopped:Microphone:Teams", Assert.Single(_presenter.Shown).Text);
    }

    [Fact]
    public void Given_StopToastShown_When_SameDeviceStopsAgainInsideQuietPeriod_Then_Suppressed()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();
        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Window);
        service.OnStateChanged(Started(Cam()));
        _time.Advance(TimeSpan.FromSeconds(1));

        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Window);

        Assert.Single(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("released again", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_StopToastShown_When_SameDeviceStopsAfterQuietPeriod_Then_ShownAgain()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();
        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Window);
        _time.Advance(Quiet);
        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(Window);

        Assert.Equal(["stopped:Camera:Teams", "started:Camera:Teams", "stopped:Camera:Teams"], _presenter.Shown.Select(t => t.Text));
    }

    // N7: no spam
    [Fact]
    public void Given_FiveStartStopCyclesInTenSeconds_When_Looping_Then_ExactlyOneStartToast()
    {
        var service = Create();

        for (var i = 0; i < 5; i++)
        {
            service.OnStateChanged(Started(Cam()));
            _time.Advance(TimeSpan.FromSeconds(1));
            service.OnStateChanged(Stopped(Cam()));
            _time.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Single(_presenter.Shown);
    }

    // ---- Pending start removal ----

    [Fact]
    public void Given_PendingStartToast_When_DeviceStopsBeforeWindowEnds_Then_ToastNeverShown()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam()));
        _time.Advance(TimeSpan.FromMilliseconds(100));

        service.OnStateChanged(Stopped(Cam()));
        _time.Advance(TimeSpan.FromSeconds(2));

        Assert.Empty(_presenter.Shown);
        Assert.Null(_time.Timers.Single().DueAt);
    }

    [Fact]
    public void Given_TwoPendingDevices_When_OneStops_Then_OnlyOtherIsShown()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam(), Mic()));
        _time.Advance(TimeSpan.FromMilliseconds(100));

        service.OnStateChanged(Change(stopped: [Cam()], active: [Mic()]));
        _time.Advance(Window);

        Assert.Equal("started:Microphone:Teams", Assert.Single(_presenter.Shown).Text);
        Assert.Empty(_presenter.Removed);
    }

    // ---- Prune ----

    [Fact]
    public void Given_OldStops_When_NewEventArrivesAfterQuietPeriod_Then_StopsForgotten()
    {
        var service = Create();
        service.OnStateChanged(Stopped(Cam()));
        service.OnStateChanged(Stopped(Cam(ZoomId, "Zoom")));
        _time.Advance(TimeSpan.FromSeconds(10));
        service.OnStateChanged(Stopped(Cam(ZoomId, "Zoom")));
        _time.Advance(TimeSpan.FromSeconds(6));

        service.OnStateChanged(Started(Cam(), Cam(ZoomId, "Zoom")));
        _time.Advance(Window);

        // Teams was released 16 s ago (forgotten); Zoom 6 s ago (kept).
        Assert.Equal("started:Camera:Teams", Assert.Single(_presenter.Shown).Text);
    }

    // ---- Timer ----

    [Fact]
    public void Given_EventsWithNothingToShow_When_Handled_Then_NoTimerCreated()
    {
        var service = Create();

        service.OnStateChanged(Change());

        Assert.Empty(_time.Timers);
    }

    [Fact]
    public void Given_TwoBursts_When_Handled_Then_TimerIsCreatedOnceAndReused()
    {
        var service = Create();

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);
        service.OnStateChanged(Started(Mic()));
        _time.Advance(Window);

        Assert.Single(_time.Timers);
        Assert.Equal(2, _presenter.Shown.Count);
        Assert.Null(_time.Timers[0].DueAt);
    }

    [Fact]
    public void Given_NothingPending_When_StaleTickArrives_Then_NothingHappens()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);
        _presenter.Calls.Clear();

        _time.Timers.Single().Fire();

        Assert.Empty(_presenter.Calls);
        Assert.Null(_time.Timers.Single().DueAt);
    }

    [Fact]
    public void Given_PendingToast_When_EarlyTickArrives_Then_RescheduledForRemainingTime()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam()));
        _time.MoveClock(TimeSpan.FromMilliseconds(200));

        _time.Timers.Single().Fire();

        Assert.Empty(_presenter.Shown);
        Assert.Equal(TimeSpan.FromMilliseconds(300), _time.Timers.Single().LastDueTime);
        _time.Advance(TimeSpan.FromMilliseconds(300));
        Assert.Single(_presenter.Shown);
    }

    [Fact]
    public void Given_ToastAlreadyDue_When_NewEventArrives_Then_TimerScheduledWithZero()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam()));
        _time.MoveClock(TimeSpan.FromSeconds(2));

        service.OnStateChanged(Started(Mic()));

        Assert.Equal(TimeSpan.Zero, _time.Timers.Single().LastDueTime);
        _time.Timers.Single().Fire();
        Assert.Equal("started:Both:Teams", Assert.Single(_presenter.Shown).Text);
    }

    // ---- Failures in the timer path ----

    [Fact]
    public void Given_PresenterThrows_When_TimerFires_Then_ExceptionIsLoggedNotPropagated()
    {
        var failure = new InvalidOperationException("Simulated toast failure.");
        _presenter.ShowException = failure;
        var service = Create();
        service.OnStateChanged(Started(Cam()));

        var exception = Record.Exception(() => _time.Advance(Window));

        Assert.Null(exception);
        Assert.Same(failure, Assert.Single(_log.Exceptions));
    }

    [Fact]
    public void Given_TextsThrow_When_TimerFires_Then_ExceptionIsLoggedNotPropagated()
    {
        var failure = new InvalidOperationException("Simulated texts failure.");
        _texts.Failure = failure;
        var service = Create();
        service.OnStateChanged(Started(Cam()));

        var exception = Record.Exception(() => _time.Advance(Window));

        Assert.Null(exception);
        Assert.Same(failure, Assert.Single(_log.Exceptions));
        Assert.Empty(_presenter.Shown);
    }

    // ---- Dispose ----

    [Fact]
    public void Given_PendingToast_When_Disposed_Then_RemovesAllAndDropsPending()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam()));
        var timer = _time.Timers.Single();

        service.Dispose();
        timer.Fire();

        Assert.Equal(1, _presenter.RemoveAllCalls);
        Assert.True(timer.IsDisposed);
        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_PendingStopToast_When_Disposed_Then_StopToastDropped()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();
        service.OnStateChanged(Stopped(Cam()));

        service.Dispose();
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_NoTimerYet_When_Disposed_Then_RemovesAll()
    {
        var service = Create();

        service.Dispose();

        Assert.Equal(1, _presenter.RemoveAllCalls);
    }

    [Fact]
    public void Given_DisposedService_When_DisposedAgain_Then_DoesNothing()
    {
        var service = Create();
        service.Dispose();

        service.Dispose();

        Assert.Equal(1, _presenter.RemoveAllCalls);
    }

    [Fact]
    public void Given_DisposedService_When_StateChanges_Then_DoesNothing()
    {
        var service = Create();
        service.Dispose();
        _presenter.Calls.Clear();

        service.OnStateChanged(Started(Cam()));
        service.OnStateChanged(Stopped(Mic()));
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Empty(_presenter.Calls);
        Assert.Empty(_time.Timers);
    }

    // ---- TagFor ----

    [Fact]
    public void Given_AppId_When_TagFor_Then_ReturnsSixteenUppercaseHexCharsDeterministically()
    {
        var tag = NotificationService.TagFor(TeamsId);

        Assert.Matches(new Regex("^[0-9A-F]{16}$"), tag);
        Assert.Equal(tag, NotificationService.TagFor(TeamsId));
        Assert.NotEqual(tag, NotificationService.TagFor(ZoomId));
    }

    // ---- Ignored apps (ATV-21) ----

    private static DeviceUsage Ignored(DeviceUsage usage) => usage with { IsIgnored = true };

    [Fact]
    public void Given_IgnoredApp_When_Started_Then_NoToastAndLogged()
    {
        var service = Create();

        service.OnStateChanged(Started(Ignored(Cam())));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("app ignored, no toast", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_PendingStartToast_When_AppBecomesIgnored_Then_ToastIsDropped()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam(), Mic()));

        service.OnStateChanged(Change(active: [Ignored(Cam()), Ignored(Mic())]));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
    }

    [Fact]
    public void Given_PendingStartToasts_When_OtherAppBecomesIgnored_Then_OnlyIgnoredAppIsDropped()
    {
        var service = Create();
        service.OnStateChanged(Started(Cam(), Cam(ZoomId, "Zoom")));

        service.OnStateChanged(Change(active: [Ignored(Cam()), Cam(ZoomId, "Zoom")]));
        _time.Advance(Window);

        var toast = Assert.Single(_presenter.Shown);
        Assert.Equal("started:Camera:Zoom", toast.Text);
    }

    [Fact]
    public void Given_NotifyOnStopOn_When_IgnoredAppStops_Then_NoStopToastAndLogged()
    {
        _settings.Update(s => s with { NotifyOnStop = true });
        var service = Create();

        service.OnStateChanged(Stopped(Ignored(Cam())));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("released; app ignored, no toast", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_IgnoredApp_When_StoppedWithNoOtherUsage_Then_StillRemovesItsToast()
    {
        var service = Create();

        service.OnStateChanged(Stopped(Ignored(Cam())));

        Assert.Equal([NotificationService.TagFor(TeamsId)], _presenter.Removed);
    }

    [Fact]
    public void Given_IgnoredAppStopped_When_StartsAgainNotIgnored_Then_StartIsWithinQuietPeriod()
    {
        var service = Create();
        service.OnStateChanged(Stopped(Ignored(Cam())));

        service.OnStateChanged(Started(Cam()));
        _time.Advance(Window);

        Assert.Empty(_presenter.Shown);
        Assert.Contains(_log.Messages, m => m.Contains("within the quiet period", StringComparison.Ordinal));
    }

    // ---- Helpers ----

    private NotificationService Create(
        bool notifyInitialUsages = true,
        TimeSpan? group = null,
        TimeSpan? quiet = null,
        TimeSpan? settle = null)
    {
        var service = new NotificationService(
            _settings,
            _presenter,
            _texts,
            _log,
            _time,
            notifyInitialUsages,
            group ?? Window,
            quiet ?? Quiet,
            settle ?? TimeSpan.Zero);
        _services.Add(service);
        return service;
    }

    private static DeviceUsage Cam(string appId = TeamsId, string name = "Teams") => Usage(DeviceKind.Camera, appId, name);

    private static DeviceUsage Mic(string appId = TeamsId, string name = "Teams") => Usage(DeviceKind.Microphone, appId, name);

    private static DeviceUsage Usage(DeviceKind kind, string appId, string name) =>
        new(kind, appId, name, new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc), "test", 100);

    private static UsageStateChangedEventArgs Started(params DeviceUsage[] started) => Started(false, started);

    private static UsageStateChangedEventArgs Started(bool isInitial, params DeviceUsage[] started) =>
        Change(started: started, active: started, isInitial: isInitial);

    private static UsageStateChangedEventArgs Stopped(params DeviceUsage[] stopped) => Change(stopped: stopped);

    private static UsageStateChangedEventArgs Change(
        DeviceUsage[]? started = null,
        DeviceUsage[]? stopped = null,
        DeviceUsage[]? active = null,
        bool isInitial = false) =>
        new(UsageState.Idle, UsageState.Idle, active ?? [], started ?? [], stopped ?? [], isInitial);
}
