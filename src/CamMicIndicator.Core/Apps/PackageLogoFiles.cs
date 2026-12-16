using System.Globalization;

namespace CamMicIndicator.Core.Apps;

/// <summary>
/// Finds the file of a package logo (ATV-23). The manifest names the logo without qualifiers
/// (<c>Assets\StoreLogo.png</c>), but the package usually has only its variants, e.g. <c>StoreLogo.scale-200.png</c> or
/// <c>Square44x44Logo.targetsize-32_altform-unplated.png</c>.
/// </summary>
public static class PackageLogoFiles
{
    private const char QualifierSeparator = '_';
    private const string TargetSizeQualifier = "targetsize-";
    private const string ScaleQualifier = "scale-";
    private const string ContrastQualifier = "contrast-";
    private const string UnplatedQualifier = "altform-unplated";

    /// <summary>
    /// The file to load for <paramref name="logoPath"/> with <paramref name="sizePx"/> pixels:
    /// <list type="number">
    /// <item>the file itself, when it exists;</item>
    /// <item>else the <c>targetsize</c> variant closest to <paramref name="sizePx"/> from above (the largest one when all
    /// are smaller), the unplated one first;</item>
    /// <item>else the <c>scale</c> variant with the largest scale (it is decoded down to the size asked);</item>
    /// <item>else null.</item>
    /// </list>
    /// High contrast variants are never chosen. May throw when the folder cannot be read.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="logoPath"/> is null or empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="sizePx"/> is not positive.</exception>
    public static string? Resolve(string logoPath, int sizePx)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logoPath);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sizePx);

        if (File.Exists(logoPath))
        {
            return logoPath;
        }

        var folder = Path.GetDirectoryName(logoPath);
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
        {
            return null;
        }

        var stem = Path.GetFileNameWithoutExtension(logoPath);
        var extension = Path.GetExtension(logoPath);
        var variants = Directory.EnumerateFiles(folder, $"{stem}.*{extension}")
            .Select(path => Variant.TryParse(path, stem, extension))
            .OfType<Variant>()
            .Where(v => !v.IsHighContrast)
            .ToList();

        return BestTargetSize(variants, sizePx)?.Path ?? BestScale(variants)?.Path;
    }

    private static Variant? BestTargetSize(List<Variant> variants, int sizePx)
    {
        var sized = variants.Where(v => v.TargetSize is not null).ToList();
        var bigEnough = sized.Where(v => v.TargetSize >= sizePx).OrderBy(v => v.TargetSize);
        var smaller = sized.Where(v => v.TargetSize < sizePx).OrderByDescending(v => v.TargetSize);
        return bigEnough.Concat(smaller)
            .GroupBy(v => v.TargetSize)
            .Select(g => g.OrderByDescending(v => v.IsUnplated).ThenBy(v => v.Path, StringComparer.OrdinalIgnoreCase).First())
            .FirstOrDefault();
    }

    private static Variant? BestScale(List<Variant> variants) =>
        variants.Where(v => v.Scale is not null)
            .OrderByDescending(v => v.Scale)
            .ThenBy(v => v.Path, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

    /// <summary>One variant of the logo and the qualifiers of its file name.</summary>
    private sealed record Variant(string Path, int? TargetSize, int? Scale, bool IsUnplated, bool IsHighContrast)
    {
        // "StoreLogo.scale-200_contrast-black.png": the qualifiers sit between the stem and the extension.
        public static Variant? TryParse(string path, string stem, string extension)
        {
            var name = System.IO.Path.GetFileName(path);
            var qualifiersLength = name.Length - stem.Length - 1 - extension.Length;
            // The search pattern of Windows also matches longer extensions ("*.png" finds ".pngx").
            if (qualifiersLength <= 0
                || !name.StartsWith(stem + ".", StringComparison.OrdinalIgnoreCase)
                || !name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var qualifiers = name.Substring(stem.Length + 1, qualifiersLength).Split(QualifierSeparator);
            return new Variant(
                path,
                NumberAfter(qualifiers, TargetSizeQualifier),
                NumberAfter(qualifiers, ScaleQualifier),
                qualifiers.Any(q => q.Equals(UnplatedQualifier, StringComparison.OrdinalIgnoreCase)),
                qualifiers.Any(q => q.StartsWith(ContrastQualifier, StringComparison.OrdinalIgnoreCase)));
        }

        private static int? NumberAfter(string[] qualifiers, string prefix)
        {
            foreach (var qualifier in qualifiers)
            {
                if (qualifier.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(qualifier.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
                    && number > 0)
                {
                    return number;
                }
            }

            return null;
        }
    }
}
