using CamMicIndicator.Core.Domain;
using CamMicIndicator.Core.Tests.TestDoubles;

namespace CamMicIndicator.Core.Tests.Domain;

/// <summary>Example scenarios of the provider contract, built only with the fake provider.</summary>
public class FakeDeviceUsageProviderScenarioTests
{
    private static readonly DateTime Since = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static readonly DeviceUsage Camera =
        new(DeviceKind.Camera, AppIds.FromExecutablePath("C:\\Apps\\Cam.exe"), "Cam", Since, "MediaFoundation", 10);

    private static readonly DeviceUsage Microphone =
        new(DeviceKind.Microphone, AppIds.FromExecutablePath("C:\\Apps\\Mic.exe"), "Mic", Since, "WASAPI", 20);

    private static List<UsageState> Record(FakeDeviceUsageProvider provider)
    {
        var states = new List<UsageState>();
        provider.UsageChanged += (_, e) => states.Add(UsageStates.FromUsages(e.Active));
        return states;
    }

    [Fact]
    public void Given_StartedProvider_When_UsagesChange_Then_StatesGoCameraBothMicrophoneIdle()
    {
        var provider = new FakeDeviceUsageProvider();
        var states = Record(provider);
        provider.Start();

        provider.SetActive(Camera);
        provider.SetActive(Camera, Microphone);
        provider.SetActive(Microphone);
        provider.SetActive();

        Assert.Equal([UsageState.Camera, UsageState.Both, UsageState.Microphone, UsageState.Idle], states);
        Assert.Empty(provider.GetActive());
    }

    [Fact]
    public void Given_SameUsages_When_SetAgain_Then_EventIsNotRaised()
    {
        var provider = new FakeDeviceUsageProvider();
        var raised = 0;
        provider.UsageChanged += (_, _) => raised++;
        provider.Start();

        provider.SetActive(Camera);
        provider.SetActive(Camera with { DisplayName = "Renamed", SinceUtc = Since.AddHours(1) });

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Given_UsagesSetBeforeStart_When_Start_Then_ReportsThem()
    {
        var provider = new FakeDeviceUsageProvider();
        var states = Record(provider);

        provider.SetActive(Camera, Microphone);

        Assert.Empty(states);
        Assert.Empty(provider.GetActive());

        provider.Start();

        Assert.Equal([UsageState.Both], states);
        Assert.Equal(2, provider.GetActive().Count);
        Assert.True(provider.IsStarted);
    }

    [Fact]
    public void Given_StartedProviderWithUsage_When_Stop_Then_ClearsAndRaises()
    {
        var provider = new FakeDeviceUsageProvider();
        var states = Record(provider);
        provider.Start();
        provider.SetActive(Camera);

        provider.Stop();

        Assert.Equal([UsageState.Camera, UsageState.Idle], states);
        Assert.Empty(provider.GetActive());
        Assert.False(provider.IsStarted);
    }

    [Fact]
    public void Given_StoppedProviderWithoutUsage_When_StartAndStop_Then_RaisesNothing()
    {
        var provider = new FakeDeviceUsageProvider();
        var raised = 0;
        provider.UsageChanged += (_, _) => raised++;

        provider.Start();
        provider.Stop();

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Given_Provider_When_StartAndStopRepeated_Then_AreIdempotent()
    {
        var provider = new FakeDeviceUsageProvider();
        var raised = 0;
        provider.UsageChanged += (_, _) => raised++;
        provider.Stop();
        provider.SetActive(Camera);

        provider.Start();
        provider.Start();
        provider.Stop();
        provider.Stop();

        Assert.Equal(1, provider.StartCount);
        Assert.Equal(1, provider.StopCount);
        Assert.Equal(2, raised);
    }

    [Fact]
    public void Given_StoppedProvider_When_Restart_Then_ReportsPendingUsagesAgain()
    {
        var provider = new FakeDeviceUsageProvider();
        var states = Record(provider);
        provider.SetActive(Microphone);
        provider.Start();
        provider.Stop();

        provider.Start();

        Assert.Equal([UsageState.Microphone, UsageState.Idle, UsageState.Microphone], states);
    }
}
