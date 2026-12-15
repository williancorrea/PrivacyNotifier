using CamMicIndicator.Core.Platform;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Platform;

public class ProcessInspectorTests
{
    private const string AppPath = "C:\\Apps\\Rec.exe";
    private const string OtherPath = "C:\\Apps\\Other.exe";

    private static readonly DateTime Started = new(2026, 3, 4, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime StartedLater = Started.AddHours(1);

    private readonly FakeProcessQueryApi _api = new();

    private ProcessInspector Create(int capacity = 8) => new(_api, capacity);

    [Fact]
    public void Given_NullApi_When_Constructed_Then_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ProcessInspector(null!, 8));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_CapacityBelowOne_When_Constructed_Then_ThrowsArgumentOutOfRangeException(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProcessInspector(_api, capacity));
    }

    [Fact]
    public void Given_DefaultConstructor_When_Used_Then_InspectsInvalidPidAndOwnProcess()
    {
        var inspector = new ProcessInspector();

        var snapshot = inspector.Inspect(0);

        Assert.Equal(ProcessStatus.NotRunning, snapshot.Status);
        Assert.True(inspector.IsRunning(Environment.ProcessId, null));
    }

    [Fact]
    public void Given_LiveProcess_When_Inspected_Then_ReturnsRunningWithPathAndStartTime()
    {
        _api.AddProcess(10, AppPath, Started);

        var snapshot = Create().Inspect(10);

        Assert.Equal(new ProcessSnapshot(10, ProcessStatus.Running, Started, AppPath, null), snapshot);
        Assert.Equal(0, _api.UndisposedCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Given_NonPositivePid_When_Inspected_Then_ReturnsNotRunningWithoutOpening(int processId)
    {
        var snapshot = Create().Inspect(processId);

        Assert.Equal(new ProcessSnapshot(processId, ProcessStatus.NotRunning, null, null, null), snapshot);
        Assert.Equal(0, _api.OpenCount);
    }

    [Fact]
    public void Given_NonexistentPid_When_Inspected_Then_ReturnsNotRunning()
    {
        var snapshot = Create().Inspect(10);

        Assert.Equal(ProcessStatus.NotRunning, snapshot.Status);
        Assert.Null(snapshot.ExecutablePath);
    }

    [Fact]
    public void Given_ExitedProcess_When_Inspected_Then_ReturnsNotRunningAndDisposesHandle()
    {
        _api.AddProcess(10, AppPath, Started).Exited = true;

        var snapshot = Create().Inspect(10);

        Assert.Equal(ProcessStatus.NotRunning, snapshot.Status);
        Assert.Equal(1, _api.OpenedHandleCount);
        Assert.Equal(0, _api.UndisposedCount);
    }

    [Fact]
    public void Given_AccessDeniedOnOpen_When_Inspected_Then_ReturnsAccessDenied()
    {
        _api.SetOpenFailure(10, ProcessOpenFailure.AccessDenied);

        var snapshot = Create().Inspect(10);

        Assert.Equal(new ProcessSnapshot(10, ProcessStatus.AccessDenied, null, null, null), snapshot);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Given_UnreadablePath_When_Inspected_Then_ReturnsAccessDeniedWithStartTime(string? path)
    {
        _api.AddProcess(10, path, Started);
        var inspector = Create();

        var snapshot = inspector.Inspect(10);

        Assert.Equal(new ProcessSnapshot(10, ProcessStatus.AccessDenied, Started, null, null), snapshot);
        Assert.Equal(0, inspector.CachedCount);
        Assert.Equal(0, _api.UndisposedCount);
    }

    [Fact]
    public void Given_PackagedApp_When_Inspected_Then_ReturnsPackageFamilyName()
    {
        _api.AddProcess(10, AppPath, Started, "Vendor.App_8wekyb3d8bbwe");

        var snapshot = Create().Inspect(10);

        Assert.Equal("Vendor.App_8wekyb3d8bbwe", snapshot.PackageFamilyName);
    }

    [Fact]
    public void Given_CachedProcess_When_InspectedAgain_Then_DoesNotReadPathOrPackageAgain()
    {
        _api.AddProcess(10, AppPath, Started, "Vendor.App_8wekyb3d8bbwe");
        var inspector = Create();

        var first = inspector.Inspect(10);
        var second = inspector.Inspect(10);

        Assert.Equal(first, second);
        Assert.Equal(1, _api.PathReadCount);
        Assert.Equal(1, _api.PackageReadCount);
        Assert.Equal(2, _api.OpenCount);
        Assert.Equal(1, inspector.CachedCount);
        Assert.Equal(0, _api.UndisposedCount);
    }

    [Fact]
    public void Given_ReusedPid_When_Inspected_Then_ReadsNewPathInsteadOfCache()
    {
        _api.AddProcess(10, AppPath, Started);
        var inspector = Create();
        inspector.Inspect(10);
        _api.AddProcess(10, OtherPath, StartedLater);

        var snapshot = inspector.Inspect(10);

        Assert.Equal(OtherPath, snapshot.ExecutablePath);
        Assert.Equal(StartedLater, snapshot.StartTimeUtc);
        Assert.Equal(2, _api.PathReadCount);
        Assert.Equal(1, inspector.CachedCount);
    }

    [Fact]
    public void Given_UnknownStartTime_When_Inspected_Then_IsNotCached()
    {
        _api.AddProcess(10, AppPath, null);
        var inspector = Create();

        inspector.Inspect(10);
        var snapshot = inspector.Inspect(10);

        Assert.Equal(AppPath, snapshot.ExecutablePath);
        Assert.Null(snapshot.StartTimeUtc);
        Assert.Equal(2, _api.PathReadCount);
        Assert.Equal(0, inspector.CachedCount);
    }

    [Fact]
    public void Given_FullCache_When_NewPidInspected_Then_CacheStartsOver()
    {
        _api.AddProcess(10, AppPath, Started);
        _api.AddProcess(11, OtherPath, Started);
        _api.AddProcess(12, AppPath, Started);
        var inspector = Create(2);
        inspector.Inspect(10);
        inspector.Inspect(11);
        Assert.Equal(2, inspector.CachedCount);

        inspector.Inspect(12);

        Assert.Equal(1, inspector.CachedCount);
    }

    [Fact]
    public void Given_FullCache_When_SamePidWithNewStartTimeInspected_Then_EntryIsReplacedWithoutClearing()
    {
        _api.AddProcess(10, AppPath, Started);
        _api.AddProcess(11, OtherPath, Started);
        var inspector = Create(2);
        inspector.Inspect(10);
        inspector.Inspect(11);
        _api.AddProcess(10, OtherPath, StartedLater);

        var snapshot = inspector.Inspect(10);

        Assert.Equal(OtherPath, snapshot.ExecutablePath);
        Assert.Equal(2, inspector.CachedCount);
    }

    [Fact]
    public void Given_LiveProcess_When_CheckedIfRunning_Then_ReturnsTrue()
    {
        _api.AddProcess(10, AppPath, Started);

        Assert.True(Create().IsRunning(10, Started));
        Assert.Equal(0, _api.UndisposedCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NonPositivePid_When_CheckedIfRunning_Then_ReturnsFalseWithoutOpening(int processId)
    {
        Assert.False(Create().IsRunning(processId, null));
        Assert.Equal(0, _api.OpenCount);
    }

    [Fact]
    public void Given_NonexistentPid_When_CheckedIfRunning_Then_ReturnsFalse()
    {
        Assert.False(Create().IsRunning(10, Started));
    }

    [Fact]
    public void Given_AccessDeniedOnOpen_When_CheckedIfRunning_Then_ReturnsTrue()
    {
        _api.SetOpenFailure(10, ProcessOpenFailure.AccessDenied);

        Assert.True(Create().IsRunning(10, Started));
    }

    [Fact]
    public void Given_ExitedProcess_When_CheckedIfRunning_Then_ReturnsFalseAndDisposesHandle()
    {
        _api.AddProcess(10, AppPath, Started).Exited = true;

        Assert.False(Create().IsRunning(10, Started));
        Assert.Equal(1, _api.OpenedHandleCount);
        Assert.Equal(0, _api.UndisposedCount);
    }

    [Fact]
    public void Given_NoExpectedStartTime_When_CheckedIfRunning_Then_ReturnsTrue()
    {
        _api.AddProcess(10, AppPath, StartedLater);

        Assert.True(Create().IsRunning(10, null));
    }

    [Fact]
    public void Given_DifferentStartTime_When_CheckedIfRunning_Then_ReturnsFalse()
    {
        _api.AddProcess(10, AppPath, StartedLater);

        Assert.False(Create().IsRunning(10, Started));
        Assert.Equal(0, _api.UndisposedCount);
    }

    [Fact]
    public void Given_UnreadableStartTime_When_CheckedIfRunning_Then_ReturnsTrue()
    {
        _api.AddProcess(10, AppPath, null);

        Assert.True(Create().IsRunning(10, Started));
    }
}
