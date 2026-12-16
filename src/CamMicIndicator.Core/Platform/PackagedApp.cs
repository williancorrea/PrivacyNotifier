using System.Diagnostics.CodeAnalysis;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Storage;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace CamMicIndicator.Core.Platform;

/// <summary>
/// The package identity of the running process (ATV-29): the MSIX package gives the app its identity, its startup task
/// and its private data folder. A run from <c>bin/</c> or <c>publish/</c> has no identity and keeps the unpackaged paths.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin wrapper over kernel32 and WinRT; the decisions are in PackagedStartupService and ToastIconLocation.")]
public static class PackagedApp
{
    /// <summary>True when the process runs with a package identity (installed from the MSIX).</summary>
    public static bool IsPackaged { get; } = HasPackageIdentity();

    /// <summary>
    /// True when Windows started the app through its startup task at logon. Only meaningful when <see cref="IsPackaged"/>:
    /// the startup task passes no arguments, so <c>--autostart</c> does not reach the app.
    /// </summary>
    public static bool IsStartupTaskActivation()
    {
        if (!IsPackaged)
        {
            return false;
        }

        return AppInstance.GetActivatedEventArgs()?.Kind == ActivationKind.StartupTask;
    }

    /// <summary>
    /// The private local folder of the package (<c>ApplicationData.Current.LocalFolder</c>), the one the
    /// <c>ms-appdata:///local/</c> URIs point to. Only valid when <see cref="IsPackaged"/>.
    /// </summary>
    public static string LocalFolderPath => ApplicationData.Current.LocalFolder.Path;

    private static unsafe bool HasPackageIdentity()
    {
        uint length = 0;
        // ERROR_INSUFFICIENT_BUFFER means there is a package name to read; APPMODEL_ERROR_NO_PACKAGE means none.
        return PInvoke.GetCurrentPackageFullName(ref length, null) == WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER;
    }
}
