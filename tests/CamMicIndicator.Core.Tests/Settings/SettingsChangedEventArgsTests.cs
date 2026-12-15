using CamMicIndicator.Core.Settings;

namespace CamMicIndicator.Core.Tests.Settings;

public class SettingsChangedEventArgsTests
{
    [Fact]
    public void Given_Settings_When_Created_Then_ExposesPreviousAndCurrent()
    {
        var previous = AppSettings.Default;
        var current = previous with { IconSize = 30 };

        var args = new SettingsChangedEventArgs(previous, current);

        Assert.Same(previous, args.Previous);
        Assert.Same(current, args.Current);
    }

    [Fact]
    public void Given_NullPrevious_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SettingsChangedEventArgs(null!, AppSettings.Default));
    }

    [Fact]
    public void Given_NullCurrent_When_Created_Then_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SettingsChangedEventArgs(AppSettings.Default, null!));
    }
}
