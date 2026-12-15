namespace CamMicIndicator.Core.Platform;

/// <summary>Reads the version resource of an executable. Implemented by <see cref="FileVersionReader"/>; tests use a fake.</summary>
public interface IFileVersionReader
{
    /// <summary>The version resource of the file, or null when the file does not exist. May throw for unreadable files.</summary>
    FileVersionDetails? Read(string path);
}

/// <summary>What <see cref="IFileVersionReader.Read"/> found; each field is null when the file does not set it.</summary>
/// <param name="FileDescription">The <c>FileDescription</c> field (e.g. <c>"Google Chrome"</c>).</param>
/// <param name="ProductName">The <c>ProductName</c> field.</param>
public sealed record FileVersionDetails(string? FileDescription, string? ProductName);
