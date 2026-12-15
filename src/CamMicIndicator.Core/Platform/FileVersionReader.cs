using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace CamMicIndicator.Core.Platform;

/// <summary><see cref="IFileVersionReader"/> over <see cref="FileVersionInfo"/>.</summary>
[ExcludeFromCodeCoverage(Justification = "Thin wrapper over FileVersionInfo; the fallback logic is in AppInfoResolver.")]
public sealed class FileVersionReader : IFileVersionReader
{
    public FileVersionDetails? Read(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        var info = FileVersionInfo.GetVersionInfo(path);
        return new FileVersionDetails(info.FileDescription, info.ProductName);
    }
}
