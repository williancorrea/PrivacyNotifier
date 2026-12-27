using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace CamMicIndicator.Core.Tests.Localization;

/// <summary>
/// Static checks over the WPF app sources (they do not load WPF): UI texts live only in Strings.resx (RNF09) and the
/// accessibility attributes of ATV-30 do not regress.
/// </summary>
public partial class AppUiTextsTests
{
    private static readonly string[] TextAttributes = ["Text", "Content", "Header", "ToolTip", "Title"];

    private static readonly string[] AutomationTextAttributes =
    [
        "AutomationProperties.Name",
        "AutomationProperties.HelpText",
        "AutomationProperties.ItemStatus",
    ];

    // Members of the generated Strings class that are not resource keys, and the file name "Strings.resx" in comments.
    private static readonly string[] NonKeyMembers = ["ResourceManager", "Culture", "resx"];

    [Fact]
    public void Given_XamlFiles_When_TextAttributesRead_Then_NoLiteralUiText()
    {
        var checkedCount = 0;
        var offenders = new List<string>();

        foreach (var file in XamlFiles())
        {
            foreach (var attribute in XDocument.Load(file).Descendants().Attributes())
            {
                var name = attribute.Name.LocalName;
                if (!TextAttributes.Contains(name) && !AutomationTextAttributes.Contains(name))
                {
                    continue;
                }

                checkedCount++;
                if (attribute.Value.Length > 0 && !attribute.Value.StartsWith('{'))
                {
                    offenders.Add($"{RelativePath(file)}: {name}=\"{attribute.Value}\"");
                }
            }
        }

        Assert.True(checkedCount > 0, "No text attribute was checked: the XAML scan found nothing.");
        Assert.True(offenders.Count == 0, "Literal UI text in XAML (RNF09):" + Environment.NewLine + string.Join(Environment.NewLine, offenders));
    }

    [Fact]
    public void Given_AppSources_When_StringsReferenced_Then_EveryKeyExistsInResx()
    {
        var keys = ReadResxKeys().ToHashSet(StringComparer.Ordinal);

        var missing = ReferencedKeys()
            .Where(pair => !keys.Contains(pair.Key))
            .Select(pair => $"{pair.Key} (in {string.Join(", ", pair.Value)})")
            .ToList();

        Assert.True(missing.Count == 0, "Strings keys referenced but missing in Strings.resx: " + string.Join("; ", missing));
    }

    [Fact]
    public void Given_ResxKeys_When_ComparedWithSources_Then_EveryKeyIsReferenced()
    {
        var referenced = ReferencedKeys().Keys.ToHashSet(StringComparer.Ordinal);

        var unused = ReadResxKeys().Where(key => !referenced.Contains(key)).ToList();

        Assert.True(unused.Count == 0, "Strings.resx keys never referenced: " + string.Join(", ", unused));
    }

    [Fact]
    public void Given_Resx_When_ValuesRead_Then_ValuesAreNotBlank()
    {
        var blank = ReadResxEntries().Where(e => string.IsNullOrWhiteSpace(e.Value)).Select(e => e.Key).ToList();

        Assert.True(blank.Count == 0, "Strings.resx keys with an empty value: " + string.Join(", ", blank));
    }

    [Fact]
    public void Given_Resx_When_KeysRead_Then_KeysAreUnique()
    {
        var keys = ReadResxKeys();

        var duplicates = keys.GroupBy(k => k, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToList();

        Assert.NotEmpty(keys);
        Assert.True(duplicates.Count == 0, "Duplicate Strings.resx keys: " + string.Join(", ", duplicates));
    }

    [Fact]
    public void Given_Resx_When_ValuesFormatted_Then_AllAreValidCompositeFormats()
    {
        object[] args = [new AnyFormattable(), new AnyFormattable(), new AnyFormattable()];
        var invalid = new List<string>();

        foreach (var (key, value) in ReadResxEntries())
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

        Assert.True(invalid.Count == 0, "Strings.resx values with an invalid format string: " + string.Join("; ", invalid));
    }

    [Fact]
    public void Given_FloatingIndicatorWindow_When_RootRead_Then_ExposesTheAppsAsHelpTextWithoutToolTip()
    {
        var root = LoadXaml("FloatingIndicatorWindow.xaml").Root!;

        Assert.Equal("Window", root.Name.LocalName);
        Assert.Equal("{Binding ToolTipText}", (string?)root.Attribute("AutomationProperties.HelpText"));
        Assert.Null(root.Attribute("ToolTip"));
    }

    [Fact]
    public void Given_UsagePanelWindow_When_RootBorderRead_Then_TabNavigationCycles()
    {
        var border = Assert.Single(LoadXaml("UsagePanelWindow.xaml").Root!.Elements(), e => e.Name.LocalName == "Border");

        Assert.Equal("Cycle", (string?)border.Attribute("KeyboardNavigation.TabNavigation"));
    }

    [Fact]
    public void Given_UsagePanelWindow_When_RootRead_Then_OpensWithoutActivation()
    {
        var root = LoadXaml("UsagePanelWindow.xaml").Root!;

        Assert.Equal("False", (string?)root.Attribute("ShowActivated"));
    }

    [Fact]
    public void Given_UsagePanelWindow_When_CloseButtonRead_Then_IsNamedAndShownOnlyForAppsThatCanBeTerminated()
    {
        var button = Assert.Single(LoadXaml("UsagePanelWindow.xaml").Descendants(), e => e.Name.LocalName == "Button");

        Assert.Contains("DataContext.TerminateAppCommand", (string?)button.Attribute("Command"), StringComparison.Ordinal);
        Assert.Equal("{Binding}", (string?)button.Attribute("CommandParameter"));
        Assert.StartsWith("{Binding CanTerminate,", (string?)button.Attribute("Visibility"), StringComparison.Ordinal);
        Assert.Equal("{x:Static res:Strings.IndicatorMenuTerminateApp}", (string?)button.Attribute("ToolTip"));
        Assert.Equal("{x:Static res:Strings.IndicatorMenuTerminateApp}", (string?)button.Attribute("AutomationProperties.Name"));
        Assert.Equal("{Binding Label}", (string?)button.Attribute("AutomationProperties.HelpText"));
    }

    [Fact]
    public void Given_UsagePanelWindow_When_AppRowRead_Then_IsFocusableWithNameAndHelpText()
    {
        var rows = LoadXaml("UsagePanelWindow.xaml").Descendants()
            .Where(e => e.Name.LocalName == "DockPanel" && e.Elements().Any(c => c.Name.LocalName == "DockPanel.ContextMenu"))
            .ToList();

        var row = Assert.Single(rows);
        Assert.Equal("True", (string?)row.Attribute("Focusable"));
        Assert.Equal("{Binding Label}", (string?)row.Attribute("AutomationProperties.Name"));
        Assert.Equal("{Binding SinceText}", (string?)row.Attribute("AutomationProperties.HelpText"));
    }

    [Fact]
    public void Given_SettingsWindow_When_SlidersAndListsRead_Then_EachHasAutomationName()
    {
        string[] controls = ["Slider", "ListBox", "ListView", "ComboBox"];

        var targets = LoadXaml("SettingsWindow.xaml").Descendants()
            .Where(e => controls.Contains(e.Name.LocalName))
            .ToList();

        Assert.NotEmpty(targets);
        var unnamed = targets
            .Where(e => string.IsNullOrWhiteSpace((string?)e.Attribute("AutomationProperties.Name")))
            .Select(e => $"{e.Name.LocalName} {(string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml"))}")
            .ToList();
        Assert.True(unnamed.Count == 0, "SettingsWindow.xaml controls without AutomationProperties.Name: " + string.Join(", ", unnamed));
    }

    [GeneratedRegex(@"\bStrings\.([A-Za-z_][A-Za-z0-9_]*)")]
    private static partial Regex StringsReference();

    private static Dictionary<string, List<string>> ReferencedKeys()
    {
        var result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var file in AppFiles("*.cs").Concat(AppFiles("*.xaml")))
        {
            foreach (Match match in StringsReference().Matches(File.ReadAllText(file)))
            {
                var key = match.Groups[1].Value;
                if (NonKeyMembers.Contains(key))
                {
                    continue;
                }

                if (!result.TryGetValue(key, out var files))
                {
                    files = [];
                    result[key] = files;
                }

                var relative = RelativePath(file);
                if (!files.Contains(relative))
                {
                    files.Add(relative);
                }
            }
        }

        return result;
    }

    private static List<KeyValuePair<string, string>> ReadResxEntries()
    {
        var path = Path.Combine(AppFolder(), "Resources", "Strings.resx");
        return XDocument.Load(path).Root!.Elements("data")
            .Where(d => d.Attribute("type") is null)
            .Select(d => new KeyValuePair<string, string>((string)d.Attribute("name")!, (string?)d.Element("value") ?? string.Empty))
            .ToList();
    }

    private static List<string> ReadResxKeys() => ReadResxEntries().Select(e => e.Key).ToList();

    private static IEnumerable<string> XamlFiles() => AppFiles("*.xaml");

    private static XDocument LoadXaml(string fileName) => XDocument.Load(Path.Combine(AppFolder(), fileName));

    private static IEnumerable<string> AppFiles(string pattern)
    {
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(AppFolder(), pattern, SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{separator}bin{separator}") && !f.Contains($"{separator}obj{separator}"))
            .OrderBy(f => f, StringComparer.Ordinal);
    }

    private static string RelativePath(string file) => Path.GetRelativePath(RepositoryRoot(), file);

    private static string AppFolder() => Path.Combine(RepositoryRoot(), "src", "CamMicIndicator.App");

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
