using CamMicIndicator.Core.IgnoredApps;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.IgnoredApps;

public sealed class IgnoredAppsEditorTests
{
    private const string TeamsId = "c:\\apps\\teams.exe";
    private const string ChromeId = "c:\\program files\\google\\chrome\\application\\chrome.exe";

    private readonly FakeSettingsService _settings = new(new AppSettings());
    private readonly FakeIgnoreAppConfirmation _confirmation = new();
    private readonly RecordingDebugLog _log = new();

    private IgnoredAppsEditor Create() => new(_settings, _confirmation, _log);

    [Fact]
    public void Given_NullSettings_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsEditor(null!, _confirmation, _log));
    }

    [Fact]
    public void Given_NullConfirmation_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsEditor(_settings, null!, _log));
    }

    [Fact]
    public void Given_NullLog_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new IgnoredAppsEditor(_settings, _confirmation, null!));
    }

    [Fact]
    public void Given_NullAppId_When_Add_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().Add(null!, "Name"));
    }

    [Fact]
    public void Given_NullDisplayName_When_Add_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().Add(TeamsId, null!));
    }

    [Fact]
    public void Given_NewApp_When_Add_Then_AddsItAndLogs()
    {
        var result = Create().Add(TeamsId, "Teams");

        Assert.Equal(IgnoreAppResult.Added, result);
        var app = Assert.Single(_settings.Current.IgnoredApps);
        Assert.Equal(new IgnoredApp(TeamsId, "Teams"), app);
        Assert.Contains(_log.Messages, m => m.Contains("added", StringComparison.Ordinal));
        Assert.Empty(_confirmation.Asked);
    }

    [Fact]
    public void Given_PaddedAppIdAndBlankName_When_Add_Then_TrimsIdAndUsesItAsName()
    {
        var result = Create().Add("  " + TeamsId + " ", "  ");

        Assert.Equal(IgnoreAppResult.Added, result);
        Assert.Equal(new IgnoredApp(TeamsId, TeamsId), Assert.Single(_settings.Current.IgnoredApps));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("pid:99")]
    public void Given_AppThatCannotBeIgnored_When_Add_Then_NotAllowedAndLogged(string appId)
    {
        var result = Create().Add(appId, "Name");

        Assert.Equal(IgnoreAppResult.NotAllowed, result);
        Assert.Equal(0, _settings.UpdateCalls);
        Assert.Contains(_log.Messages, m => m.Contains("cannot be ignored", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_AppAlreadyInList_When_AddWithOtherCase_Then_AlreadyIgnored()
    {
        _settings.Update(s => s with { IgnoredApps = [new IgnoredApp(TeamsId, "Teams")] });
        var updates = _settings.UpdateCalls;

        var result = Create().Add(TeamsId.ToUpperInvariant(), "Teams");

        Assert.Equal(IgnoreAppResult.AlreadyIgnored, result);
        Assert.Equal(updates, _settings.UpdateCalls);
    }

    [Fact]
    public void Given_ListThatIsNotACollection_When_Add_Then_KeepsExistingAppsAndAppends()
    {
        _settings.Update(s => s with { IgnoredApps = new ReadOnlyOnlyList([new IgnoredApp(TeamsId, "Teams")]) });

        var result = Create().Add("c:\\apps\\zoom.exe", "Zoom");

        Assert.Equal(IgnoreAppResult.Added, result);
        Assert.Equal(2, _settings.Current.IgnoredApps.Count);
    }

    // Implements only IReadOnlyList<T>, so the spread in the editor cannot take the ICollection fast path.
    private sealed class ReadOnlyOnlyList(IgnoredApp[] items) : IReadOnlyList<IgnoredApp>
    {
        public int Count => items.Length;

        public IgnoredApp this[int index] => items[index];

        public IEnumerator<IgnoredApp> GetEnumerator() => ((IEnumerable<IgnoredApp>)items).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Fact]
    public void Given_BrowserAndUserConfirms_When_Add_Then_AddsAfterAsking()
    {
        _confirmation.Answer = true;

        var result = Create().Add(ChromeId, "Chrome");

        Assert.Equal(IgnoreAppResult.Added, result);
        Assert.Equal(["Chrome"], _confirmation.Asked);
        Assert.Single(_settings.Current.IgnoredApps);
    }

    [Fact]
    public void Given_BrowserAndUserDeclines_When_Add_Then_CancelledAndLogged()
    {
        _confirmation.Answer = false;

        var result = Create().Add(ChromeId, "Chrome");

        Assert.Equal(IgnoreAppResult.Cancelled, result);
        Assert.Empty(_settings.Current.IgnoredApps);
        Assert.Contains(_log.Messages, m => m.Contains("not confirmed", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_NullAppId_When_Remove_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Create().Remove(null!));
    }

    [Fact]
    public void Given_AppNotInList_When_Remove_Then_ReturnsFalse()
    {
        var removed = Create().Remove(TeamsId);

        Assert.False(removed);
        Assert.Equal(0, _settings.UpdateCalls);
    }

    [Fact]
    public void Given_AppInList_When_RemoveWithOtherCase_Then_RemovesOnlyThatApp()
    {
        _settings.Update(s => s with
        {
            IgnoredApps = [new IgnoredApp(TeamsId, "Teams"), new IgnoredApp("c:\\apps\\zoom.exe", "Zoom")],
        });

        var removed = Create().Remove(TeamsId.ToUpperInvariant());

        Assert.True(removed);
        Assert.Equal("c:\\apps\\zoom.exe", Assert.Single(_settings.Current.IgnoredApps).AppId);
        Assert.Contains(_log.Messages, m => m.Contains("removed", StringComparison.Ordinal));
    }
}
