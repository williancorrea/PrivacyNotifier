namespace CamMicIndicator.Core.Platform;

/// <summary>
/// Reads where the logo of an installed package is (ATV-23). Implemented by <see cref="PackageInfoReader"/>; tests use a
/// fake.
/// </summary>
public interface IPackageLogoReader
{
    /// <summary>
    /// Full path of the logo declared in the manifest of the package (<c>Package.Logo</c>), or null when the package is
    /// not found or declares none. The file itself may not exist: the manifest names the logo without its scale
    /// qualifier (see <see cref="Apps.PackageLogoFiles"/>). May throw when the package store cannot be read.
    /// </summary>
    string? GetLogoPath(string packageFamilyName);
}
