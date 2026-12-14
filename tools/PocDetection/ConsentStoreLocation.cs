using Microsoft.Win32;

namespace PocDetection;

/// <summary>
/// Where the consent store lives: the hives to read and the path of the store inside each hive.
/// Tests point it to a scratch key instead of the real Windows store.
/// </summary>
internal sealed record ConsentStoreLocation(IReadOnlyList<(string Name, RegistryKey Root)> Hives, string StorePath)
{
    public const string WindowsStorePath =
        @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore";

    public static IReadOnlyList<(DeviceKind Device, string Capability)> Capabilities { get; } =
    [
        (DeviceKind.Camera, "webcam"),
        (DeviceKind.Microphone, "microphone"),
        (DeviceKind.ScreenCapture, "graphicsCaptureProgrammatic"),
        (DeviceKind.ScreenCaptureNoBorder, "graphicsCaptureWithoutBorder"),
    ];

    public static ConsentStoreLocation Default { get; } = new(
        [("HKCU", Registry.CurrentUser), ("HKLM", Registry.LocalMachine)],
        WindowsStorePath);

    public string CapabilityPath(string capability) => $@"{StorePath}\{capability}";
}
