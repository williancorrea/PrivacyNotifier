namespace PocDetection.Tests;

public class OptionsTests
{
    [Fact]
    public void Given_NoArguments_When_Parse_Then_ReturnsDefaults()
    {
        var options = Options.Parse([]);

        Assert.False(options.Once);
        Assert.False(options.ShowHelp);
        Assert.Null(options.LogPath);
        Assert.Equal(TimeSpan.FromSeconds(2), options.PollInterval);
    }

    [Fact]
    public void Given_OnceArgument_When_Parse_Then_OnceIsSet()
    {
        Assert.True(Options.Parse(["--once"]).Once);
    }

    [Theory]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("/?")]
    public void Given_HelpArgument_When_Parse_Then_ShowHelpIsSet(string argument)
    {
        Assert.True(Options.Parse([argument]).ShowHelp);
    }

    [Fact]
    public void Given_PollArgument_When_Parse_Then_UsesIntervalInSeconds()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(500), Options.Parse(["--poll", "0.5"]).PollInterval);
    }

    [Fact]
    public void Given_LogArgument_When_Parse_Then_LogPathIsSet()
    {
        Assert.Equal("poc.log", Options.Parse(["--log", "poc.log"]).LogPath);
    }

    [Fact]
    public void Given_SeveralArguments_When_Parse_Then_AllAreApplied()
    {
        var options = Options.Parse(["--once", "--poll", "3", "--log", "poc.log"]);

        Assert.True(options.Once);
        Assert.Equal(TimeSpan.FromSeconds(3), options.PollInterval);
        Assert.Equal("poc.log", options.LogPath);
    }

    [Fact]
    public void Given_UnknownArgument_When_Parse_Then_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() => Options.Parse(["--verbose"]));

        Assert.Contains("--verbose", exception.Message);
    }

    [Theory]
    [InlineData("--poll")]
    [InlineData("--log")]
    public void Given_OptionWithoutValue_When_Parse_Then_ThrowsArgumentException(string argument)
    {
        var exception = Assert.Throws<ArgumentException>(() => Options.Parse([argument]));

        Assert.Contains("Missing value", exception.Message);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0.05")]
    [InlineData("61")]
    public void Given_InvalidPollInterval_When_Parse_Then_ThrowsArgumentException(string value)
    {
        var exception = Assert.Throws<ArgumentException>(() => Options.Parse(["--poll", value]));

        Assert.Contains("Invalid poll interval", exception.Message);
    }

    [Fact]
    public void Given_Usage_When_Read_Then_DescribesEveryOption()
    {
        Assert.Contains("--once", Options.Usage);
        Assert.Contains("--poll", Options.Usage);
        Assert.Contains("--log", Options.Usage);
        Assert.Contains("--help", Options.Usage);
    }
}
