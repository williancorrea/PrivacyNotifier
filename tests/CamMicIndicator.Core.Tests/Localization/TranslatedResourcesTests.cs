using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using CamMicIndicator.Core.Localization;

namespace CamMicIndicator.Core.Tests.Localization;

/// <summary>
/// Static checks of the translations (ATV-35): every translated resource mirrors the neutral one, the language lists of
/// the app and of the package agree with <see cref="AppLanguages.Choices"/>, and the MSIX manifest texts exist in every
/// declared language.
/// </summary>
public partial class TranslatedResourcesTests
{
    private const string NeutralResource = "Strings.resx";

    private const string NeutralLanguage = "pt-BR";

    private static readonly string[] DateKeys =
        ["IndicatorAppSince", "IndicatorSince", "HistoryDayValue", "HistoryDateTimeValue", "HistoryTimeValue"];

    /// <summary>Resource file of every translation, i.e. of every language but the neutral one.</summary>
    public static TheoryData<string> Translations => ToTheoryData(TranslationFiles());

    /// <summary>Resource file of every language, the neutral one included.</summary>
    public static TheoryData<string> AllResources => ToTheoryData(TranslationFiles().Prepend(NeutralResource));

    /// <summary>Languages declared by the package manifest.</summary>
    public static TheoryData<string> PackageLanguages => ToTheoryData(ReadManifestLanguages());

    [Theory]
    [MemberData(nameof(Translations))]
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
    [MemberData(nameof(Translations))]
    public void Given_Translation_When_ValuesRead_Then_NoneIsBlank(string file)
    {
        var entries = ReadResx(file);

        var blank = entries.Where(e => string.IsNullOrWhiteSpace(e.Value)).Select(e => e.Key).ToList();

        Assert.NotEmpty(entries);
        Assert.True(blank.Count == 0, $"{file} has blank values: " + string.Join(", ", blank));
    }

    [Theory]
    [MemberData(nameof(Translations))]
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
    [MemberData(nameof(Translations))]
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

    [Theory]
    [MemberData(nameof(AllResources))]
    public void Given_Resource_When_DateFormatsRead_Then_OnlyStandardSpecifiers(string file)
    {
        var entries = ReadResx(file);
        var offenders = new List<string>();

        foreach (var key in DateKeys)
        {
            Assert.True(entries.TryGetValue(key, out var value), $"{file} lacks the key {key}.");
            Assert.True(FormatSpecifier().IsMatch(value!), $"{file} {key} has no date/time format specifier.");
            offenders.AddRange(FormatSpecifier().Matches(value!)
                .Where(m => m.Groups[1].Value is not ("t" or "d" or "g"))
                .Select(m => $"{file} {key}: {m.Value}"));
        }

        Assert.True(offenders.Count == 0, "Hard-coded date/time patterns: " + string.Join("; ", offenders));
    }

    [Theory]
    [MemberData(nameof(AllResources))]
    public void Given_Resource_When_BrowseFilterRead_Then_HasOneSeparatorAndExePattern(string file)
    {
        var filter = ReadResx(file)["IgnoredAppsBrowseFilter"];

        Assert.EndsWith("|*.exe", filter, StringComparison.Ordinal);
        Assert.Equal(1, filter.Count(c => c == '|'));
    }

    [Theory]
    [MemberData(nameof(AllResources))]
    public void Given_Resource_When_HistoryTabMentioned_Then_UsesTheTabName(string file)
    {
        var entries = ReadResx(file);
        var tab = entries["SettingsSectionHistory"];

        Assert.Contains(tab, entries["HistoryDisabled"], StringComparison.Ordinal);
        Assert.Contains(tab, entries["SettingsAboutPrivacy"], StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(AllResources))]
    public void Given_Resource_When_AboutTextsRead_Then_QuoteTheCurrentControlNames(string file)
    {
        var entries = ReadResx(file);

        Assert.Contains(entries["SettingsHistoryEnabled"], entries["SettingsAboutPrivacy"], StringComparison.Ordinal);
        Assert.Contains(entries["IndicatorMenuTerminateApp"], entries["SettingsAboutTerminate"], StringComparison.Ordinal);
    }

    [Fact]
    public void Given_ResourceFolder_When_TranslationsListed_Then_OnePerChoiceButTheNeutral()
    {
        var files = Directory.EnumerateFiles(AppResourcesFolder(), "Strings.*.resx").Select(f => Path.GetFileName(f));

        AssertSameSet(TranslationFiles(), files);
    }

    [Fact]
    public void Given_LanguageNames_When_Read_Then_OneDistinctNamePerLanguage()
    {
        var names = ReadResx("LanguageNames.resx");

        AssertSameSet(Languages(), names.Keys);
        Assert.DoesNotContain(names.Values, string.IsNullOrWhiteSpace);
        Assert.Equal(names.Count, names.Values.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Given_AppProject_When_SatelliteLanguagesRead_Then_SameAsChoices()
    {
        var project = XDocument.Load(
            Path.Combine(RepositoryRoot(), "src", "CamMicIndicator.App", "CamMicIndicator.App.csproj"));

        var element = Assert.Single(project.Descendants("SatelliteResourceLanguages"));

        AssertSameSet(Languages(), element.Value.Split(';'));
    }

    [Fact]
    public void Given_PackageManifest_When_LanguagesResolved_Then_EachChoiceExactlyOnce()
    {
        var resolved = ReadManifestLanguages()
            .Select(language => AppLanguages.Resolve(AppLanguages.System, language));

        AssertSameSet(Languages(), resolved);
    }

    [Fact]
    public void Given_PackageManifest_When_ResourcesRead_Then_PortugueseBrazilIsTheDefault()
    {
        Assert.Equal(NeutralLanguage, ReadManifestLanguages()[0]);
    }

    [Fact]
    public void Given_PackageStrings_When_FoldersListed_Then_SameAsManifestLanguages()
    {
        var folders = Directory.EnumerateDirectories(Path.Combine(MsixFolder(), "Strings"))
            .Select(f => Path.GetFileName(f));

        AssertSameSet(ReadManifestLanguages(), folders);
    }

    [Theory]
    [MemberData(nameof(PackageLanguages))]
    public void Given_PackageManifest_When_ResourceReferencesRead_Then_EachExistsInResw(string language)
    {
        var manifestText = File.ReadAllText(Path.Combine(MsixFolder(), "AppxManifest.xml"));
        var referenced = MsResourceReference().Matches(manifestText).Select(m => m.Groups[1].Value)
            .Distinct(StringComparer.Ordinal).ToList();
        var resw = ReadPackageStrings(language);

        var missing = referenced.Where(k => !resw.TryGetValue(k, out var value) || string.IsNullOrWhiteSpace(value)).ToList();

        Assert.NotEmpty(referenced);
        Assert.True(missing.Count == 0, $"Resources.resw ({language}) lacks or blanks: " + string.Join(", ", missing));
    }

    [Theory]
    [MemberData(nameof(PackageLanguages))]
    public void Given_PackageStrings_When_DisplayNameRead_Then_IsTheProductName(string language)
    {
        Assert.Equal(AppConstants.ProductName, ReadPackageStrings(language)["AppDisplayName"]);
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

    private static IEnumerable<string> Languages() => AppLanguages.Choices.Where(c => c != AppLanguages.System);

    private static IEnumerable<string> TranslationFiles() =>
        Languages().Where(c => c != NeutralLanguage).Select(c => $"Strings.{c}.resx");

    private static TheoryData<string> ToTheoryData(IEnumerable<string> values)
    {
        var data = new TheoryData<string>();
        foreach (var value in values)
        {
            data.Add(value);
        }

        return data;
    }

    // Ordered comparison, so that a duplicate on either side fails too.
    private static void AssertSameSet(IEnumerable<string> expected, IEnumerable<string> actual) =>
        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));

    private static List<string> ReadManifestLanguages() =>
        XDocument.Load(Path.Combine(MsixFolder(), "AppxManifest.xml"))
            .Descendants().Where(e => e.Name.LocalName == "Resource")
            .Select(e => (string)e.Attribute("Language")!).ToList();

    private static Dictionary<string, string> ReadPackageStrings(string language) =>
        ReadResx(Path.Combine("Strings", language, "Resources.resw"), MsixFolder());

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
