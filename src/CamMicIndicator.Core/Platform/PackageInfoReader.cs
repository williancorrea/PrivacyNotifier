using System.Diagnostics.CodeAnalysis;
using Windows.Management.Deployment;

namespace CamMicIndicator.Core.Platform;

/// <summary>
/// <see cref="IPackageInfoReader"/> over the WinRT <see cref="PackageManager"/>. Reads only the local package store of the
/// current user (no administrator, no network).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Thin wrapper over the WinRT PackageManager; the fallback logic is in AppInfoResolver.")]
public sealed class PackageInfoReader : IPackageInfoReader
{
    public string? GetDisplayName(string packageFamilyName)
    {
        // An empty user security id means the current user.
        foreach (var package in new PackageManager().FindPackagesForUser(string.Empty, packageFamilyName))
        {
            var displayName = package.DisplayName;
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                return displayName;
            }
        }

        return null;
    }
}
