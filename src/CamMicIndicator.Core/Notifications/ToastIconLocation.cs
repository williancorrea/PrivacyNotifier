namespace CamMicIndicator.Core.Notifications;

/// <summary>
/// Where the toast icons are written and how a toast reaches them (ATV-23, ATV-29). The unpackaged app writes to
/// <c>%LOCALAPPDATA%</c> and gives the toast a <c>file:///</c> URI. In the MSIX package that folder is redirected to a
/// private copy the notification platform does not see, so the icons go to the local folder of the package and the toast
/// gets an <c>ms-appdata:///local/</c> URI.
/// </summary>
public sealed class ToastIconLocation
{
    private const string PackageLocalUriBase = $"ms-appdata:///local/{AppConstants.ToastIconsFolderName}/";

    private readonly bool _isPackaged;

    private ToastIconLocation(string folder, bool isPackaged)
    {
        Folder = folder;
        _isPackaged = isPackaged;
    }

    /// <summary>Folder of the icon files.</summary>
    public string Folder { get; }

    /// <summary>The unpackaged app: <see cref="AppConstants.ToastIconsFolder"/> with <c>file:///</c> URIs.</summary>
    public static ToastIconLocation ForUnpackaged(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        return new ToastIconLocation(folder, isPackaged: false);
    }

    /// <summary>The MSIX package: a folder under its local folder, with <c>ms-appdata:///local/</c> URIs.</summary>
    /// <param name="packageLocalFolder">The local folder of the package (<c>ApplicationData.Current.LocalFolder</c>).</param>
    public static ToastIconLocation ForPackaged(string packageLocalFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageLocalFolder);
        return new ToastIconLocation(Path.Combine(packageLocalFolder, AppConstants.ToastIconsFolderName), isPackaged: true);
    }

    /// <summary>The URI a toast uses to show the icon file at <paramref name="path"/> (a file of <see cref="Folder"/>).</summary>
    public Uri ToUri(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return _isPackaged
            ? new Uri(PackageLocalUriBase + Uri.EscapeDataString(Path.GetFileName(path)), UriKind.Absolute)
            : new Uri(path, UriKind.Absolute);
    }
}
