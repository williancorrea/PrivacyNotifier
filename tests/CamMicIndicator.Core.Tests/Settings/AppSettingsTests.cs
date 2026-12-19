using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Tests.Settings;

public class AppSettingsTests
{
    [Fact]
    public void Given_Defaults_When_Read_Then_MatchAnalysisSection81()
    {
        var settings = AppSettings.Default;

        Assert.Equal(AppSettings.CurrentVersion, settings.Version);
        Assert.True(settings.ShowFloatingIcon);
        Assert.Equal(FloatingIconMode.OnlyWhenActive, settings.FloatingIconMode);
        Assert.Equal(40, settings.IconSize);
        Assert.Equal(0.9, settings.IconOpacity);
        Assert.Null(settings.Position);
        Assert.False(settings.ClickThrough);
        Assert.False(settings.HideFromScreenCapture);
        Assert.True(settings.NotifyOnStart);
        Assert.False(settings.NotifyOnStop);
        Assert.True(settings.StartWithWindows);
        Assert.Empty(settings.IgnoredApps);
    }

    [Fact]
    public void Given_Defaults_When_ReadHistory_Then_IsOffWith30Days()
    {
        Assert.False(AppSettings.Default.HistoryEnabled);
        Assert.Equal(30, AppSettings.Default.HistoryRetentionDays);
    }

    [Fact]
    public void Given_Defaults_When_ReadLanguage_Then_FollowsWindows()
    {
        Assert.Empty(AppSettings.Default.Language);
        Assert.Empty(new AppSettings().Language);
    }

    [Fact]
    public void Given_Constants_When_Read_Then_HaveExpectedRanges()
    {
        Assert.Equal(1, AppSettings.CurrentVersion);
        Assert.Equal(24, AppSettings.MinIconSize);
        Assert.Equal(64, AppSettings.MaxIconSize);
        Assert.Equal(0.4, AppSettings.MinIconOpacity);
        Assert.Equal(1.0, AppSettings.MaxIconOpacity);
    }

    [Fact]
    public void Given_Records_When_Compared_Then_IconPositionAndIgnoredAppUseValueEquality()
    {
        Assert.Equal(new IconPosition("M1", 1, 2), new IconPosition("M1", 1, 2));
        Assert.Equal(new IgnoredApp("a", "A"), new IgnoredApp("a", "A"));
    }

    [Fact]
    public void Given_Defaults_When_ReadPulseContinuously_Then_IsFalse()
    {
        Assert.False(AppSettings.Default.PulseContinuously);
    }
}
