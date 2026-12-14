using Microsoft.Win32;

namespace PocDetection.Tests;

public class ConsentStoreLocationTests
{
    [Fact]
    public void Given_DefaultLocation_When_Read_Then_PointsToWindowsStoreInBothHives()
    {
        var location = ConsentStoreLocation.Default;

        Assert.Equal(
            [("HKCU", Registry.CurrentUser), ("HKLM", Registry.LocalMachine)],
            location.Hives);
        Assert.Equal(
            @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore",
            location.StorePath);
    }

    [Fact]
    public void Given_Capabilities_When_Read_Then_MapCameraAndMicrophoneToTheirKeys()
    {
        Assert.Equal(
            [(DeviceKind.Camera, "webcam"), (DeviceKind.Microphone, "microphone")],
            ConsentStoreLocation.Capabilities);
    }

    [Fact]
    public void Given_Capability_When_CapabilityPath_Then_AppendsItToTheStorePath()
    {
        var location = new ConsentStoreLocation([], @"Software\Store");

        Assert.Equal(@"Software\Store\webcam", location.CapabilityPath("webcam"));
    }
}
