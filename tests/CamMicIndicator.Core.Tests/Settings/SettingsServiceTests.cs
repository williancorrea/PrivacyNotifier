using System.Text.Json;
using CamMicIndicator.Core.Diagnostics;
using CamMicIndicator.Core.Settings;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Settings;

public sealed class SettingsServiceTests : IDisposable
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "CamMicIndicatorTests-" + Guid.NewGuid().ToString("N"));
    private readonly RecordingDebugLog _log = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    public SettingsServiceTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string FilePath => Path.Combine(_directory, "settings.json");

    private string BackupPath => FilePath + ".bak";

    private string TempPath => FilePath + ".tmp";

    private SettingsService Create(IDebugLog? log = null, TimeSpan? delay = null) =>
        new(FilePath, log ?? _log, _time, delay ?? Delay);

    private static void AssertDefaults(AppSettings settings)
    {
        Assert.Equal(AppSettings.Default.Version, settings.Version);
        Assert.True(settings.ShowFloatingIcon);
        Assert.Equal(FloatingIconMode.OnlyWhenActive, settings.FloatingIconMode);
        Assert.Equal(40, settings.IconSize);
        Assert.Equal(0.9, settings.IconOpacity);
        Assert.Null(settings.Position);
        Assert.False(settings.ClickThrough);
        Assert.False(settings.HideFromScreenCapture);
        Assert.True(settings.NotifyOnStart);
        Assert.False(settings.NotifyOnStop);
        Assert.True(settings.StartWithWindows);
        Assert.Empty(settings.IgnoredApps);
    }

    // ---- constructor and properties ----

    [Fact]
    public void Given_ValidArguments_When_Created_Then_ExposesPaths()
    {
        using var service = Create();

        Assert.Equal(FilePath, service.FilePath);
        Assert.Equal(FilePath + ".bak", service.BackupFilePath);
        Assert.Equal(FilePath + ".tmp", service.TemporaryFilePath);
        Assert.Same(AppSettings.Default, service.Current);
        Assert.Equal(TimeSpan.FromMilliseconds(500), SettingsService.DefaultSaveDelay);
    }

    [Fact]
    public void Given_RelativePath_When_Created_Then_PathIsFull()
    {
        using var service = new SettingsService("settings.json", _log, _time, Delay);

        Assert.True(Path.IsPathRooted(service.FilePath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankPath_When_Created_Then_Throws(string? path)
    {
        Assert.ThrowsAny<ArgumentException>(() => new SettingsService(path!, _log, _time, Delay));
    }

    [Fact]
    public void Given_RootPath_When_Created_Then_Throws()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;

        Assert.Throws<ArgumentException>(() => new SettingsService(root, _log, _time, Delay));
    }

    [Fact]
    public void Given_NullLog_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SettingsService(FilePath, null!, _time, Delay));
    }

    [Fact]
    public void Given_NullTime_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SettingsService(FilePath, _log, null!, Delay));
    }

    [Fact]
    public void Given_NegativeDelay_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SettingsService(FilePath, _log, _time, TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void Given_ZeroDelay_When_Created_Then_Accepted()
    {
        using var service = Create(delay: TimeSpan.Zero);

        Assert.NotNull(service);
    }

    // ---- C1 ----

    [Fact]
    public void Given_MissingFile_When_Load_Then_DefaultsAndFileNotCreated()
    {
        using var service = Create();

        service.Load();

        AssertDefaults(service.Current);
        Assert.Equal(AppSettings.Default, service.Current);
        Assert.False(File.Exists(FilePath));
        Assert.Contains(_log.Messages, m => m.Contains("not found", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_MissingFile_When_UpdateAndDelayElapses_Then_FileCreated()
    {
        using var service = Create();
        service.Load();

        service.Update(s => s with { IconSize = 30 });
        Assert.False(File.Exists(FilePath));
        _time.Advance(Delay);

        Assert.True(File.Exists(FilePath));
        Assert.False(File.Exists(TempPath));
    }

    [Fact]
    public void Given_MissingDirectory_When_Flush_Then_DirectoryAndFileCreated()
    {
        var nested = Path.Combine(_directory, "a", "b", "settings.json");
        using var service = new SettingsService(nested, _log, _time, Delay);
        service.Update(s => s with { IconSize = 30 });

        Assert.True(service.Flush());

        Assert.True(File.Exists(nested));
    }

    // ---- C2 ----

    [Fact]
    public void Given_SavedSettings_When_LoadedByNewService_Then_ValuesEqual()
    {
        var expected = new AppSettings
        {
            ShowFloatingIcon = false,
            FloatingIconMode = FloatingIconMode.Always,
            IconSize = 52,
            IconOpacity = 0.55,
            Position = new IconPosition("\\\\.\\DISPLAY2", -120, 340),
            ClickThrough = true,
            HideFromScreenCapture = true,
            NotifyOnStart = false,
            NotifyOnStop = true,
            StartWithWindows = false,
            IgnoredApps = [new IgnoredApp("teams.exe", "Teams"), new IgnoredApp("zoom.exe", "Zoom")],
        };
        using (var first = Create())
        {
            first.Update(_ => expected);
            Assert.True(first.Flush());
        }

        using var second = Create();
        second.Load();

        var actual = second.Current;
        Assert.Equal(expected with { IgnoredApps = [] }, actual with { IgnoredApps = [] });
        Assert.Equal(expected.IgnoredApps, actual.IgnoredApps);
    }

    // ---- C3 ----

    [Fact]
    public void Given_OutOfRangeValues_When_Load_Then_ClampedAndLogged()
    {
        File.WriteAllText(FilePath, """{ "iconSize": 500, "iconOpacity": 7 }""");
        using var service = Create();

        service.Load();

        Assert.Equal(64, service.Current.IconSize);
        Assert.Equal(1.0, service.Current.IconOpacity);
        Assert.Contains(_log.Messages, m => m.Contains("Settings file adjusted", StringComparison.Ordinal)
            && m.Contains("iconSize 500 -> 64", StringComparison.Ordinal)
            && m.Contains("iconOpacity 7 -> 1", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_HistorySettingsInJson_When_Load_Then_ReadsThem()
    {
        File.WriteAllText(FilePath, """{ "historyEnabled": true, "historyRetentionDays": 90 }""");
        using var service = Create();

        service.Load();

        Assert.True(service.Current.HistoryEnabled);
        Assert.Equal(90, service.Current.HistoryRetentionDays);
    }

    [Fact]
    public void Given_InvalidRetentionInJson_When_Load_Then_DefaultAndLogged()
    {
        File.WriteAllText(FilePath, """{ "historyRetentionDays": 45 }""");
        using var service = Create();

        service.Load();

        Assert.Equal(30, service.Current.HistoryRetentionDays);
        Assert.Contains(_log.Messages, m => m.Contains("historyRetentionDays 45 -> 30", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_HistorySettings_When_Saved_Then_JsonHasCamelCaseNames()
    {
        using var service = Create();
        service.Update(s => s with { HistoryEnabled = true, HistoryRetentionDays = 7 });

        Assert.True(service.Flush());

        using var document = JsonDocument.Parse(File.ReadAllText(FilePath));
        Assert.True(document.RootElement.GetProperty("historyEnabled").GetBoolean());
        Assert.Equal(7, document.RootElement.GetProperty("historyRetentionDays").GetInt32());
    }

    [Fact]
    public void Given_LanguageInJson_When_Load_Then_ReadsIt()
    {
        File.WriteAllText(FilePath, """{ "language": "es" }""");
        using var service = Create();

        service.Load();

        Assert.Equal("es", service.Current.Language);
    }

    [Fact]
    public void Given_InvalidLanguageInJson_When_Load_Then_SystemAndLogged()
    {
        File.WriteAllText(FilePath, """{ "language": "fr" }""");
        using var service = Create();

        service.Load();

        Assert.Empty(service.Current.Language);
        Assert.Contains(_log.Messages, m => m.Contains("language 'fr' -> ''", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_Language_When_Saved_Then_JsonHasCamelCaseName()
    {
        using var service = Create();
        service.Update(s => s with { Language = "en" });

        Assert.True(service.Flush());

        using var document = JsonDocument.Parse(File.ReadAllText(FilePath));
        Assert.Equal("en", document.RootElement.GetProperty("language").GetString());
    }

    [Fact]
    public void Given_BelowRangeValues_When_Load_Then_ClampedToMinimum()
    {
        File.WriteAllText(FilePath, """{ "iconSize": 3, "iconOpacity": 0.01 }""");
        using var service = Create();

        service.Load();

        Assert.Equal(24, service.Current.IconSize);
        Assert.Equal(0.4, service.Current.IconOpacity);
    }

    [Fact]
    public void Given_OutOfRangeUpdate_When_Update_Then_NormalizedAndLogged()
    {
        using var service = Create();

        service.Update(s => s with { IconSize = 1000 });

        Assert.Equal(64, service.Current.IconSize);
        Assert.Contains(_log.Messages, m => m.StartsWith("Settings change adjusted", StringComparison.Ordinal));
    }

    // ---- C4 ----

    [Theory]
    [InlineData("{ not json")]
    [InlineData("")]
    [InlineData("   \r\n  ")]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    public void Given_InvalidContent_When_Load_Then_DefaultsAndMovedToBackup(string content)
    {
        File.WriteAllText(FilePath, content);
        using var service = Create();

        service.Load();

        AssertDefaults(service.Current);
        Assert.False(File.Exists(FilePath));
        Assert.Equal(content, File.ReadAllText(BackupPath));
        Assert.Contains(_log.Messages, m => m.Contains("moved to", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_LiteralNull_When_Load_Then_LogsNoSettingsObject()
    {
        File.WriteAllText(FilePath, "null");
        using var service = Create();

        service.Load();

        Assert.Contains(_log.Messages, m => m.Contains("holds no settings object", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_ExistingBackup_When_LoadInvalidFile_Then_BackupOverwritten()
    {
        File.WriteAllText(BackupPath, "old backup");
        File.WriteAllText(FilePath, "{ broken");
        using var service = Create();

        service.Load();

        Assert.Equal("{ broken", File.ReadAllText(BackupPath));
    }

    [Fact]
    public void Given_BackupPathIsDirectory_When_LoadInvalidFile_Then_DefaultsAndLoggedWithoutThrow()
    {
        Directory.CreateDirectory(BackupPath);
        File.WriteAllText(FilePath, "{ broken");
        using var service = Create();

        service.Load();

        AssertDefaults(service.Current);
        Assert.Contains(_log.Messages, m => m.Contains("Could not move", StringComparison.Ordinal));
        Assert.NotEmpty(_log.Exceptions);
    }

    [Fact]
    public void Given_LockedFile_When_Load_Then_DefaultsAndFileNotMoved()
    {
        File.WriteAllText(FilePath, """{ "iconSize": 50 }""");
        using var service = Create();

        using (new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            service.Load();
        }

        AssertDefaults(service.Current);
        Assert.True(File.Exists(FilePath));
        Assert.False(File.Exists(BackupPath));
        Assert.Contains(_log.Messages, m => m.Contains("Could not read", StringComparison.Ordinal));
    }

    // ---- C5 / C6 ----

    [Fact]
    public void Given_CommentsAndTrailingCommas_When_Load_Then_ReadNormally()
    {
        File.WriteAllText(FilePath, """
            {
              // line comment
              "iconSize": 50, /* block comment */
              "notifyOnStop": true,
              "ignoredApps": [ { "appId": "a.exe", "displayName": "A", }, ],
            }
            """);
        using var service = Create();

        service.Load();

        Assert.Equal(50, service.Current.IconSize);
        Assert.True(service.Current.NotifyOnStop);
        Assert.Equal([new IgnoredApp("a.exe", "A")], service.Current.IgnoredApps);
        Assert.False(File.Exists(BackupPath));
    }

    [Fact]
    public void Given_DifferentPropertyCase_When_Load_Then_ReadNormally()
    {
        File.WriteAllText(FilePath, """{ "ICONSIZE": 33, "IconOpacity": 0.5 }""");
        using var service = Create();

        service.Load();

        Assert.Equal(33, service.Current.IconSize);
        Assert.Equal(0.5, service.Current.IconOpacity);
    }

    [Fact]
    public void Given_UnknownProperty_When_Load_Then_IgnoredAndOthersKept()
    {
        File.WriteAllText(FilePath, """{ "futureThing": { "x": 1 }, "iconSize": 31 }""");
        using var service = Create();

        service.Load();

        Assert.Equal(31, service.Current.IconSize);
        Assert.False(File.Exists(BackupPath));
    }

    [Theory]
    [InlineData("""{ "floatingIconMode": 1 }""")]
    [InlineData("""{ "floatingIconMode": "Sometimes" }""")]
    public void Given_InvalidEnumValue_When_Load_Then_FileIsInvalidAndBackedUp(string content)
    {
        File.WriteAllText(FilePath, content);
        using var service = Create();

        service.Load();

        AssertDefaults(service.Current);
        Assert.True(File.Exists(BackupPath));
    }

    [Fact]
    public void Given_EnumAsText_When_Load_Then_Read()
    {
        File.WriteAllText(FilePath, """{ "floatingIconMode": "Always" }""");
        using var service = Create();

        service.Load();

        Assert.Equal(FloatingIconMode.Always, service.Current.FloatingIconMode);
    }

    // ---- version ----

    [Fact]
    public void Given_NewerVersion_When_Load_Then_LogsAndLoadsWithCurrentVersion()
    {
        File.WriteAllText(FilePath, """{ "version": 7, "iconSize": 35 }""");
        using var service = Create();

        service.Load();

        Assert.Equal(35, service.Current.IconSize);
        Assert.Equal(AppSettings.CurrentVersion, service.Current.Version);
        Assert.Contains(_log.Messages, m => m.Contains("newer", StringComparison.Ordinal));
        Assert.False(File.Exists(BackupPath));
    }

    [Fact]
    public void Given_MissingOrOlderVersion_When_Load_Then_CurrentVersionAndNoNewerMessage()
    {
        File.WriteAllText(FilePath, """{ "version": 0 }""");
        using var service = Create();

        service.Load();

        Assert.Equal(AppSettings.CurrentVersion, service.Current.Version);
        Assert.DoesNotContain(_log.Messages, m => m.Contains("newer", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_FileWithoutVersion_When_Load_Then_CurrentVersion()
    {
        File.WriteAllText(FilePath, "{}");
        using var service = Create();

        service.Load();

        Assert.Equal(AppSettings.CurrentVersion, service.Current.Version);
    }

    // ---- JSON format ----

    [Fact]
    public void Given_Settings_When_Saved_Then_JsonIsCamelCaseWithEnumTextAndNoComments()
    {
        using var service = Create();
        service.Update(s => s with
        {
            FloatingIconMode = FloatingIconMode.Always,
            Position = new IconPosition("M", 1, 2),
            IgnoredApps = [new IgnoredApp("a.exe", "A")],
        });

        Assert.True(service.Flush());

        var json = File.ReadAllText(FilePath);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("version").GetInt32());
        Assert.True(root.GetProperty("showFloatingIcon").GetBoolean());
        Assert.Equal("Always", root.GetProperty("floatingIconMode").GetString());
        Assert.Equal(40, root.GetProperty("iconSize").GetInt32());
        Assert.Equal("M", root.GetProperty("position").GetProperty("monitor").GetString());
        Assert.Equal("a.exe", root.GetProperty("ignoredApps")[0].GetProperty("appId").GetString());
        Assert.DoesNotContain("//", json, StringComparison.Ordinal);
        Assert.DoesNotContain("/*", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Given_DefaultMode_When_Saved_Then_EnumIsOnlyWhenActiveText()
    {
        using var service = Create();
        service.Update(s => s with { IconSize = 41 });
        service.Flush();

        Assert.Contains("\"OnlyWhenActive\"", File.ReadAllText(FilePath), StringComparison.Ordinal);
    }

    // ---- C7 atomic write ----

    [Fact]
    public void Given_ExistingFile_When_FlushSucceeds_Then_ReplacedAndTempRemoved()
    {
        File.WriteAllText(FilePath, """{ "iconSize": 30 }""");
        using var service = Create();
        service.Load();
        service.Update(s => s with { IconSize = 55 });

        Assert.True(service.Flush());

        Assert.False(File.Exists(TempPath));
        using var reload = Create();
        reload.Load();
        Assert.Equal(55, reload.Current.IconSize);
    }

    [Fact]
    public void Given_NoFile_When_FlushSucceeds_Then_MovedAndTempRemoved()
    {
        using var service = Create();
        service.Update(s => s with { IconSize = 55 });

        Assert.True(service.Flush());

        Assert.True(File.Exists(FilePath));
        Assert.False(File.Exists(TempPath));
    }

    [Fact]
    public void Given_TempPathIsDirectory_When_Flush_Then_FalseAndPreviousFileIntactAndRetrySucceeds()
    {
        const string original = """{ "iconSize": 30 }""";
        File.WriteAllText(FilePath, original);
        using var service = Create();
        service.Load();
        Directory.CreateDirectory(TempPath);
        service.Update(s => s with { IconSize = 55 });

        Assert.False(service.Flush());

        Assert.Equal(original, File.ReadAllText(FilePath));
        Assert.Contains(_log.Messages, m => m.Contains("Could not save", StringComparison.Ordinal));
        Assert.NotEmpty(_log.Exceptions);

        Directory.Delete(TempPath);
        Assert.True(service.Flush());
        using var reload = Create();
        reload.Load();
        Assert.Equal(55, reload.Current.IconSize);
    }

    [Fact]
    public void Given_TargetLocked_When_Flush_Then_FalseAndRetrySucceeds()
    {
        File.WriteAllText(FilePath, """{ "iconSize": 30 }""");
        using var service = Create();
        service.Load();
        service.Update(s => s with { IconSize = 55 });

        using (new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.False(service.Flush());
        }

        Assert.True(service.Flush());
        using var reload = Create();
        reload.Load();
        Assert.Equal(55, reload.Current.IconSize);
    }

    [Fact]
    public void Given_NothingPending_When_Flush_Then_TrueAndNothingWritten()
    {
        using var service = Create();
        service.Load();

        Assert.True(service.Flush());

        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void Given_FlushedChanges_When_FlushAgain_Then_TrueWithoutRewriting()
    {
        using var service = Create();
        service.Update(s => s with { IconSize = 50 });
        Assert.True(service.Flush());
        var written = File.GetLastWriteTimeUtc(FilePath);
        File.Delete(FilePath);

        Assert.True(service.Flush());

        Assert.False(File.Exists(FilePath));
        Assert.True(written > DateTime.MinValue);
    }

    // ---- C8 events ----

    [Fact]
    public void Given_Subscriber_When_Update_Then_RaisedOnCallerThreadAfterCurrentUpdatedWithNormalizedValue()
    {
        using var service = Create();
        service.Load();
        SettingsChangedEventArgs? received = null;
        AppSettings? currentInHandler = null;
        var handlerThread = -1;
        service.SettingsChanged += (sender, args) =>
        {
            Assert.Same(service, sender);
            received = args;
            currentInHandler = service.Current;
            handlerThread = Environment.CurrentManagedThreadId;
        };

        service.Update(s => s with { IconSize = 999 });

        Assert.NotNull(received);
        Assert.Equal(Environment.CurrentManagedThreadId, handlerThread);
        Assert.Equal(40, received.Previous.IconSize);
        Assert.Equal(64, received.Current.IconSize);
        Assert.Same(received.Current, currentInHandler);
        Assert.Same(received.Current, service.Current);
    }

    [Fact]
    public void Given_NoSubscriber_When_Update_Then_NoThrow()
    {
        using var service = Create();

        service.Update(s => s with { IconSize = 30 });

        Assert.Equal(30, service.Current.IconSize);
    }

    [Fact]
    public void Given_Subscriber_When_Load_Then_NotRaised()
    {
        File.WriteAllText(FilePath, """{ "iconSize": 50 }""");
        using var service = Create();
        var raised = false;
        service.SettingsChanged += (_, _) => raised = true;

        service.Load();

        Assert.False(raised);
        Assert.Equal(50, service.Current.IconSize);
    }

    [Fact]
    public void Given_NullChange_When_Update_Then_Throws()
    {
        using var service = Create();

        Assert.Throws<ArgumentNullException>(() => service.Update(null!));
    }

    [Fact]
    public void Given_ChangeReturningNull_When_Update_Then_ThrowsAndStateUnchanged()
    {
        using var service = Create();

        Assert.Throws<InvalidOperationException>(() => service.Update(_ => null!));

        Assert.Same(AppSettings.Default, service.Current);
        Assert.True(service.Flush());
        Assert.False(File.Exists(FilePath));
    }

    // ---- debounce ----

    [Fact]
    public void Given_SeveralUpdates_When_DelayElapses_Then_WrittenOnceAfterLastRestartedDelay()
    {
        using var service = Create();

        service.Update(s => s with { IconSize = 30 });
        _time.Advance(TimeSpan.FromMilliseconds(400));
        service.Update(s => s with { IconSize = 31 });
        _time.Advance(TimeSpan.FromMilliseconds(400));
        service.Update(s => s with { IconSize = 32 });
        _time.Advance(TimeSpan.FromMilliseconds(499));

        Assert.False(File.Exists(FilePath));

        _time.Advance(TimeSpan.FromMilliseconds(1));

        Assert.True(File.Exists(FilePath));
        Assert.Equal(1, _log.Messages.Count(m => m.StartsWith("Settings saved", StringComparison.Ordinal)));
        Assert.Contains("\"iconSize\": 32", File.ReadAllText(FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_TimerSaved_When_UpdateAgain_Then_SavedAgainWithSameTimer()
    {
        using var service = Create();
        service.Update(s => s with { IconSize = 30 });
        _time.Advance(Delay);

        service.Update(s => s with { IconSize = 33 });
        _time.Advance(Delay);

        Assert.Equal(1, _time.ActiveTimerCount);
        Assert.Contains("\"iconSize\": 33", File.ReadAllText(FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_DelayedSaveFails_When_Elapsed_Then_LoggedAndRetriedOnFlush()
    {
        using var service = Create();
        Directory.CreateDirectory(TempPath);
        service.Update(s => s with { IconSize = 30 });

        _time.Advance(Delay);

        Assert.False(File.Exists(FilePath));
        Assert.Contains(_log.Messages, m => m.Contains("Could not save", StringComparison.Ordinal));

        Directory.Delete(TempPath);
        Assert.True(service.Flush());
        Assert.True(File.Exists(FilePath));
    }

    [Fact]
    public void Given_PendingChanges_When_Load_Then_DiscardedAndNothingWritten()
    {
        File.WriteAllText(FilePath, """{ "iconSize": 50 }""");
        using var service = Create();
        service.Update(s => s with { IconSize = 30 });

        service.Load();
        _time.Advance(Delay);

        Assert.Equal(50, service.Current.IconSize);
        Assert.Contains("\"iconSize\": 50", File.ReadAllText(FilePath), StringComparison.Ordinal);
        Assert.True(service.Flush());
        Assert.Contains("\"iconSize\": 50", File.ReadAllText(FilePath), StringComparison.Ordinal);
    }

    // ---- dispose ----

    [Fact]
    public void Given_PendingChanges_When_Dispose_Then_WrittenAndTimerDisposed()
    {
        var service = Create();
        service.Update(s => s with { IconSize = 44 });
        Assert.Equal(1, _time.ActiveTimerCount);

        service.Dispose();

        Assert.Equal(0, _time.ActiveTimerCount);
        Assert.Contains("\"iconSize\": 44", File.ReadAllText(FilePath), StringComparison.Ordinal);
    }

    [Fact]
    public void Given_NoChanges_When_Dispose_Then_NothingWritten()
    {
        var service = Create();
        service.Load();

        service.Dispose();

        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void Given_Disposed_When_DisposeAgain_Then_NoThrowAndNoSecondWrite()
    {
        var service = Create();
        service.Update(s => s with { IconSize = 44 });
        service.Dispose();
        File.Delete(FilePath);

        service.Dispose();

        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void Given_Disposed_When_UsedAgain_Then_ThrowsObjectDisposed()
    {
        var service = Create();
        service.Dispose();

        Assert.Throws<ObjectDisposedException>(() => service.Update(s => s));
        Assert.Throws<ObjectDisposedException>(() => service.Flush());
        Assert.Throws<ObjectDisposedException>(() => service.Load());
    }

    [Fact]
    public void Given_WriteFailsAtDispose_When_Dispose_Then_LoggedWithoutThrow()
    {
        var service = Create();
        Directory.CreateDirectory(TempPath);
        service.Update(s => s with { IconSize = 44 });

        service.Dispose();

        Assert.Contains(_log.Messages, m => m.Contains("Could not save", StringComparison.Ordinal));
    }

    // ---- unexpected failures ----

    [Fact]
    public void Given_UnexpectedFailureInTimerSave_When_Elapsed_Then_LoggedSwallowedAndDirtyKept()
    {
        var log = new ThrowingDebugLog("Settings saved");
        using var service = Create(log);
        service.Update(s => s with { IconSize = 30 });

        _time.Advance(Delay);

        Assert.Contains(log.Messages, m => m.Contains("Unexpected failure", StringComparison.Ordinal));

        log.ThrowEnabled = false;
        Assert.True(service.Flush());
        Assert.Equal(1, log.Messages.Count(m => m.Contains("Settings saved", StringComparison.Ordinal)) - 1);
    }

    [Fact]
    public void Given_UnexpectedFailureInFlush_When_Flush_Then_ThrowsAndDirtyRestored()
    {
        var log = new ThrowingDebugLog("Settings saved");
        using var service = Create(log);
        service.Update(s => s with { IconSize = 30 });

        Assert.Throws<InvalidOperationException>(() => service.Flush());

        log.ThrowEnabled = false;
        var savedBefore = log.Messages.Count(m => m.Contains("Settings saved", StringComparison.Ordinal));
        Assert.True(service.Flush());
        var savedAfter = log.Messages.Count(m => m.Contains("Settings saved", StringComparison.Ordinal));
        Assert.Equal(savedBefore + 1, savedAfter);
    }

    [Fact]
    public void Given_PulseContinuously_When_FlushedAndLoaded_Then_UsesCamelCaseName()
    {
        using (var first = Create())
        {
            first.Update(s => s with { PulseContinuously = true });
            Assert.True(first.Flush());
        }

        using var document = JsonDocument.Parse(File.ReadAllText(FilePath));
        Assert.True(document.RootElement.GetProperty("pulseContinuously").GetBoolean());

        using var second = Create();
        second.Load();
        Assert.True(second.Current.PulseContinuously);
    }
}
