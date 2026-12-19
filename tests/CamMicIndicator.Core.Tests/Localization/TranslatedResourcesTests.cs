using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CamMicIndicator.Core.Tests.Localization;

/// <summary>
/// Static checks of the translations (ATV-35): the English and Spanish resources mirror the neutral one, and the MSIX
/// manifest texts exist in every declared language.
/// </summary>
public partial class TranslatedResourcesTests
{
    private static readonly string[] Translations = ["Strings.en.resx", "Strings.es.resx"];

    private static readonly string[] AllResources = ["Strings.resx", "Strings.en.resx", "Strings.es.resx"];

    private static readonly string[] DateKeys =
        ["IndicatorAppSince", "IndicatorSince", "HistoryDayValue", "HistoryDateTimeValue", "HistoryTimeValue"];

    private static readonly string[] ManifestLanguages = ["pt-BR", "en-US", "es-ES"];

    [Theory]
    [InlineData("Strings.en.resx")]
    [InlineData("Strings.es.resx")]
    public void Given_Translation_When_KeysCompared_Then_SameSetAsNeutral(string file)
    {
        var neutral = ReadResx("Strings.resx").Keys.ToHashSet(StringComparer.Ordinal);
        var translated = ReadResx(file).Keys.ToHashSet(StringComparer.Ordinal);

        var missing = neutral.Except(translated).Order(StringComparer.Ordinal).ToList();
        var extra = translated.Except(neutral).Order(StringComparer.Ordinal).ToList();

        Assert.True(missing.Count == 0, $"{file} is missing keys: " + string.Join(", ", missing));
        Assert.True(extra.Count == 0, $"{file} has extra keys: " + string.Join(", ", extra));
    }

    [Theory]
    [InlineData("Strings.en.resx")]
    [InlineData("Strings.es.resx")]
    public void Given_Translation_When_ValuesRead_Then_NoneIsBlank(string file)
    {
        var entries = ReadResx(file);

        var blank = entries.Where(e => string.IsNullOrWhiteSpace(e.Value)).Select(e => e.Key).ToList();

        Assert.NotEmpty(entries);
        Assert.True(blank.Count == 0, $"{file} has blank values: " + string.Join(", ", blank));
    }

    [Theory]
    [InlineData("Strings.en.resx")]
    [InlineData("Strings.es.resx")]
    public void Given_Translation_When_PlaceholdersCompared_Then_SameIndexesAsNeutral(string file)
    {
        var neutral = ReadResx("Strings.resx");
        var translated = ReadResx(file);
        var mismatches = new List<string>();

        foreach (var (key, value) in translated.Where(e => neutral.ContainsKey(e.Key)))
        {
            var expected = PlaceholderIndexes(neutral[key]);
            var actual = PlaceholderIndexes(value);
            if (!expected.SequenceEqual(actual))
            {
                mismatches.Add($"{key}: expected [{string.Join(",", expected)}] but found [{string.Join(",", actual)}]");
            }
        }

        Assert.True(mismatches.Count == 0, $"{file} placeholder mismatches: " + string.Join("; ", mismatches));
    }

    [Theory]
    [InlineData("Strings.en.resx")]
    [InlineData("Strings.es.resx")]
    public void Given_Translation_When_Formatted_Then_AllAreValidCompositeFormats(string file)
    {
        object[] args = [new AnyFormattable(), new AnyFormattable(), new AnyFormattable()];
        var invalid = new List<string>();

        foreach (var (key, value) in ReadResx(file))
        {
            try
            {
                _ = string.Format(CultureInfo.InvariantCulture, value, args);
            }
            catch (FormatException ex)
            {
                invalid.Add($"{key}: {ex.Message}");
            }
        }

        Assert.True(invalid.Count == 0, $"{file} has invalid format strings: " + string.Join("; ", invalid));
    }

    [Fact]
    public void Given_AllResources_When_DateFormatsRead_Then_OnlyStandardSpecifiers()
    {
        var offenders = new List<string>();

        foreach (var file in AllResources)
        {
            var entries = ReadResx(file);
            foreach (var key in DateKeys)
            {
                Assert.True(entries.TryGetValue(key, out var value), $"{file} lacks the key {key}.");
                foreach (Match match in FormatSpecifier().Matches(value!))
                {
                    if (match.Groups[1].Value is not ("t" or "d" or "g"))
                    {
                        offenders.Add($"{file} {key}: {match.Value}");
                    }
                }

                Assert.True(
                    FormatSpecifier().IsMatch(value!),
                    $"{file} {key} has no date/time format specifier.");
            }
        }

        Assert.True(offenders.Count == 0, "Hard-coded date/time patterns: " + string.Join("; ", offenders));
    }

    [Fact]
    public void Given_Translations_When_FilesChecked_Then_BothExist()
    {
        foreach (var file in Translations)
        {
            Assert.True(File.Exists(Path.Combine(AppResourcesFolder(), file)), $"{file} does not exist.");
        }
    }

    [Fact]
    public void Given_PackageManifest_When_ResourcesRead_Then_DeclaresThePortugueseEnglishAndSpanishLanguages()
    {
        var manifest = XDocument.Load(Path.Combine(MsixFolder(), "AppxManifest.xml"));

        var languages = manifest.Descendants().Where(e => e.Name.LocalName == "Resource")
            .Select(e => (string?)e.Attribute("Language")).ToList();

        Assert.Equal(ManifestLanguages.Order(StringComparer.Ordinal), languages.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    [InlineData("es-ES")]
    public void Given_PackageManifest_When_ResourceReferencesRead_Then_EachExistsInResw(string language)
    {
        var manifestText = File.ReadAllText(Path.Combine(MsixFolder(), "AppxManifest.xml"));
        var referenced = MsResourceReference().Matches(manifestText).Select(m => m.Groups[1].Value)
            .Distinct(StringComparer.Ordinal).ToList();
        var resw = ReadResx(Path.Combine("Strings", language, "Resources.resw"), MsixFolder());

        var missing = referenced.Where(k => !resw.TryGetValue(k, out var value) || string.IsNullOrWhiteSpace(value)).ToList();

        Assert.NotEmpty(referenced);
        Assert.True(missing.Count == 0, $"Resources.resw ({language}) lacks or blanks: " + string.Join(", ", missing));
    }

    [GeneratedRegex(@"ms-resource:([A-Za-z0-9_.]+)")]
    private static partial Regex MsResourceReference();

    [GeneratedRegex(@"\{\d+:([^}]*)\}")]
    private static partial Regex FormatSpecifier();

    [GeneratedRegex(@"\{(\d+)(?:[,:][^}]*)?\}")]
    private static partial Regex Placeholder();

    private static List<int> PlaceholderIndexes(string value) =>
        Placeholder().Matches(value).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))
            .Distinct().Order().ToList();

    private static Dictionary<string, string> ReadResx(string file, string? folder = null)
    {
        var path = Path.Combine(folder ?? AppResourcesFolder(), file);
        return XDocument.Load(path).Root!.Elements("data")
            .Where(d => d.Attribute("type") is null)
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string?)d.Element("value") ?? string.Empty, StringComparer.Ordinal);
    }

    private static string AppResourcesFolder() => Path.Combine(RepositoryRoot(), "src", "CamMicIndicator.App", "Resources");

    private static string MsixFolder() => Path.Combine(RepositoryRoot(), "installer", "msix");

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "CamMicIndicator.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return directory.FullName;
    }

    /// <summary>Formattable stub that accepts any format specifier, so only the placeholder syntax is validated.</summary>
    private sealed class AnyFormattable : IFormattable
    {
        public string ToString(string? format, IFormatProvider? formatProvider) => "x";

        public override string ToString() => "x";
    }
}
