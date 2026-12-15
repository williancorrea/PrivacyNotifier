namespace CamMicIndicator.Core.Platform;

/// <summary>
/// Reads the installed packages of the current user. Implemented by <see cref="PackageInfoReader"/>; tests use a fake.
/// </summary>
public interface IPackageInfoReader
{
    /// <summary>
    /// Localized display name of the package (e.g. <c>"Câmera do Windows"</c> (Windows Camera) for <c>Microsoft.WindowsCamera_8wekyb3d8bbwe</c>),
    /// or null when the package is not found or has no name. May throw when the package store cannot be read.
    /// </summary>
    string? GetDisplayName(string packageFamilyName);
}
