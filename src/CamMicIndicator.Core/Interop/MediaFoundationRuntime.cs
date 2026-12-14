using System.Diagnostics.CodeAnalysis;
using Windows.Win32;

namespace CamMicIndicator.Core.Interop;

/// <summary>Process-wide Media Foundation lifetime: <c>MFStartup</c> on the first lease, <c>MFShutdown</c> after the last.</summary>
[ExcludeFromCodeCoverage(Justification = "Binds ReferenceCountedStartup (tested) to the Media Foundation P/Invoke calls.")]
internal static class MediaFoundationRuntime
{
    // MF_VERSION = MF_SDK_VERSION << 16 | MF_API_VERSION.
    private const uint MfVersion = 0x00020070;
    private const uint MfStartupFull = 0;

    private static readonly ReferenceCountedStartup Runtime = new(
        static () => PInvoke.MFStartup(MfVersion, MfStartupFull).ThrowOnFailure(),
        static () => PInvoke.MFShutdown());

    /// <summary>Starts Media Foundation if needed; dispose the lease when done.</summary>
    /// <exception cref="System.Runtime.InteropServices.COMException">MFStartup failed.</exception>
    /// <exception cref="DllNotFoundException">Media Foundation is not installed (Windows "N" editions).</exception>
    public static IDisposable Acquire() => Runtime.Acquire();
}
