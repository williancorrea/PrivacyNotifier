using CamMicIndicator.Core.Startup;

namespace CamMicIndicator.Core.Tests.Startup;

public class InstanceCommandTextTests
{
    [Fact]
    public void Given_ShowSettings_When_ToText_Then_ReturnsWireText()
    {
        Assert.Equal("show-settings", InstanceCommandText.ToText(InstanceCommand.ShowSettings));
    }

    [Fact]
    public void Given_UnknownCommand_When_ToText_Then_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => InstanceCommandText.ToText((InstanceCommand)999));
    }

    [Fact]
    public void Given_ValidText_When_TryParse_Then_ReturnsCommand()
    {
        var parsed = InstanceCommandText.TryParse("show-settings", out var command);

        Assert.True(parsed);
        Assert.Equal(InstanceCommand.ShowSettings, command);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("SHOW-SETTINGS")]
    [InlineData("garbage")]
    public void Given_InvalidText_When_TryParse_Then_ReturnsFalse(string? text)
    {
        var parsed = InstanceCommandText.TryParse(text, out var command);

        Assert.False(parsed);
        Assert.Equal(default, command);
    }
}
