using CamMicIndicator.Core.Localization;
using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Tests.Settings;

public class AppSettingsNormalizerTests
{
    private static (AppSettings Result, List<string> Corrections) Run(AppSettings settings)
    {
        var corrections = new List<string>();
        return (AppSettingsNormalizer.Normalize(settings, corrections), corrections);
    }

    [Fact]
    public void Given_NullSettings_When_Normalize_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => AppSettingsNormalizer.Normalize(null!, []));
    }

    [Fact]
    public void Given_NullCorrections_When_Normalize_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => AppSettingsNormalizer.Normalize(AppSettings.Default, null!));
    }

    [Fact]
    public void Given_ValidSettings_When_Normalize_Then_UnchangedWithoutCorrections()
    {
        var settings = AppSettings.Default with
        {
            FloatingIconMode = FloatingIconMode.Always,
            IconSize = 24,
            IconOpacity = 1.0,
            Position = new IconPosition("M1", 3, 4),
            IgnoredApps = [new IgnoredApp("a.exe", "A")],
        };

        var (result, corrections) = Run(settings);

        Assert.Empty(corrections);
        Assert.Equal(settings.Position, result.Position);
        Assert.Equal(FloatingIconMode.Always, result.FloatingIconMode);
        Assert.Equal(24, result.IconSize);
        Assert.Equal(1.0, result.IconOpacity);
        Assert.Equal([new IgnoredApp("a.exe", "A")], result.IgnoredApps);
    }

    public static TheoryData<string> ValidLanguages
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var choice in AppLanguages.Choices)
            {
                data.Add(choice);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(ValidLanguages))]
    public void Given_ValidLanguage_When_Normalize_Then_KeptWithoutCorrection(string language)
    {
        var (result, corrections) = Run(AppSettings.Default with { Language = language });

        Assert.Equal(language, result.Language);
        Assert.Empty(corrections);
    }

    [Theory]
    [InlineData("el")]
    [InlineData("EN")]
    [InlineData(null)]
    public void Given_UnknownOrNullLanguage_When_Normalize_Then_SystemWithCorrection(string? language)
    {
        var (result, corrections) = Run(AppSettings.Default with { Language = language! });

        Assert.Empty(result.Language);
        var correction = Assert.Single(corrections);
        Assert.Contains($"language '{language}' -> ''", correction, StringComparison.Ordinal);
    }

    [Fact]
    public void Given_AnyVersion_When_Normalize_Then_VersionIsCurrent()
    {
        var (result, _) = Run(AppSettings.Default with { Version = 99 });

        Assert.Equal(AppSettings.CurrentVersion, result.Version);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(30)]
    [InlineData(90)]
    public void Given_AllowedRetention_When_Normalize_Then_UnchangedWithoutCorrection(int days)
    {
        var (result, corrections) = Run(AppSettings.Default with { HistoryRetentionDays = days });

        Assert.Equal(days, result.HistoryRetentionDays);
        Assert.Empty(corrections);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-7)]
    [InlineData(45)]
    [InlineData(365)]
    public void Given_RetentionNotAllowed_When_Normalize_Then_DefaultAndCorrection(int days)
    {
        var (result, corrections) = Run(AppSettings.Default with { HistoryRetentionDays = days });

        Assert.Equal(30, result.HistoryRetentionDays);
        Assert.Contains(corrections, c => c.StartsWith("historyRetentionDays", StringComparison.Ordinal));
    }

    [Fact]
    public void Given_UndefinedMode_When_Normalize_Then_DefaultAndCorrection()
    {
        var (result, corrections) = Run(AppSettings.Default with { FloatingIconMode = (FloatingIconMode)42 });

        Assert.Equal(AppSettings.Default.FloatingIconMode, result.FloatingIconMode);
        Assert.Contains(corrections, c => c.Contains("floatingIconMode 42", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(500, 64)]
    [InlineData(65, 64)]
    [InlineData(23, 24)]
    [InlineData(-5, 24)]
    public void Given_IconSizeOutOfRange_When_Normalize_Then_Clamped(int size, int expected)
    {
        var (result, corrections) = Run(AppSettings.Default with { IconSize = size });

        Assert.Equal(expected, result.IconSize);
        Assert.Single(corrections);
    }

    [Theory]
    [InlineData(5.0, 1.0)]
    [InlineData(0.1, 0.4)]
    [InlineData(-1.0, 0.4)]
    [InlineData(double.NaN, 0.9)]
    [InlineData(double.PositiveInfinity, 0.9)]
    [InlineData(double.NegativeInfinity, 0.9)]
    public void Given_OpacityInvalid_When_Normalize_Then_ClampedOrDefault(double opacity, double expected)
    {
        var (result, corrections) = Run(AppSettings.Default with { IconOpacity = opacity });

        Assert.Equal(expected, result.IconOpacity);
        Assert.Single(corrections);
    }

    [Fact]
    public void Given_NullPosition_When_Normalize_Then_StaysNull()
    {
        var (result, _) = Run(AppSettings.Default with { Position = null });

        Assert.Null(result.Position);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankMonitor_When_Normalize_Then_MonitorIsNull(string monitor)
    {
        var (result, corrections) = Run(AppSettings.Default with { Position = new IconPosition(monitor, 1, 2) });

        Assert.Equal(new IconPosition(null, 1, 2), result.Position);
        Assert.Empty(corrections);
    }

    [Fact]
    public void Given_NullMonitor_When_Normalize_Then_PositionKept()
    {
        var position = new IconPosition(null, 1, 2);

        var (result, _) = Run(AppSettings.Default with { Position = position });

        Assert.Same(position, result.Position);
    }

    [Fact]
    public void Given_NamedMonitor_When_Normalize_Then_PositionKept()
    {
        var position = new IconPosition("DISPLAY1", 1, 2);

        var (result, _) = Run(AppSettings.Default with { Position = position });

        Assert.Same(position, result.Position);
    }

    [Fact]
    public void Given_NullIgnoredApps_When_Normalize_Then_EmptyListAndCorrection()
    {
        var (result, corrections) = Run(AppSettings.Default with { IgnoredApps = null! });

        Assert.Empty(result.IgnoredApps);
        Assert.Single(corrections);
    }

    [Fact]
    public void Given_BadEntries_When_Normalize_Then_DroppedTrimmedAndDeduplicated()
    {
        var apps = new IgnoredApp?[]
        {
            null,
            new(null!, "NoId"),
            new("   ", "Blank"),
            new("  Teams.exe ", "Teams"),
            new("TEAMS.EXE", "Teams again"),
            new("zoom.exe", ""),
            new("chrome.exe", null!),
            new("obs.exe", "  "),
        };

        var (result, corrections) = Run(AppSettings.Default with { IgnoredApps = apps! });

        Assert.Equal(
            [
                new IgnoredApp("Teams.exe", "Teams"),
                new IgnoredApp("zoom.exe", "zoom.exe"),
                new IgnoredApp("chrome.exe", "chrome.exe"),
                new IgnoredApp("obs.exe", "obs.exe"),
            ],
            result.IgnoredApps);
        Assert.Equal(4, corrections.Count);
    }
}
