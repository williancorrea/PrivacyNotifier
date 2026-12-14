using CamMicIndicator.Core.Startup;

namespace CamMicIndicator.Core.Tests.Startup;

public class AppArgumentsTests
{
    [Fact]
    public void Given_NoArguments_When_Parse_Then_AllFlagsAreOff()
    {
        var result = AppArguments.Parse([]);

        Assert.False(result.IsAutostart);
        Assert.False(result.IsDebugLogEnabled);
        Assert.Empty(result.UnknownArguments);
    }

    [Fact]
    public void Given_AutostartFlag_When_Parse_Then_IsAutostartIsTrue()
    {
        var result = AppArguments.Parse(["--autostart"]);

        Assert.True(result.IsAutostart);
        Assert.False(result.IsDebugLogEnabled);
    }

    [Fact]
    public void Given_AutostartFlagInUpperCase_When_Parse_Then_IsAutostartIsTrue()
    {
        var result = AppArguments.Parse(["--AUTOSTART"]);

        Assert.True(result.IsAutostart);
    }

    [Fact]
    public void Given_DebugLogFlagInMixedCase_When_Parse_Then_IsDebugLogEnabledIsTrue()
    {
        var result = AppArguments.Parse(["--Debug-Log"]);

        Assert.True(result.IsDebugLogEnabled);
        Assert.False(result.IsAutostart);
    }

    [Fact]
    public void Given_UnknownArguments_When_Parse_Then_TheyAreCollectedInOrder()
    {
        var result = AppArguments.Parse(["--foo", "--autostart", "bar", "--debug-log"]);

        Assert.True(result.IsAutostart);
        Assert.True(result.IsDebugLogEnabled);
        Assert.Equal(["--foo", "bar"], result.UnknownArguments);
    }

    [Fact]
    public void Given_RepeatedFlags_When_Parse_Then_FlagsStayOnAndNothingIsUnknown()
    {
        var result = AppArguments.Parse(["--autostart", "--autostart"]);

        Assert.True(result.IsAutostart);
        Assert.Empty(result.UnknownArguments);
    }

    [Fact]
    public void Given_Switches_When_Read_Then_HaveExpectedText()
    {
        Assert.Equal("--autostart", AppArguments.AutostartSwitch);
        Assert.Equal("--debug-log", AppArguments.DebugLogSwitch);
    }
}
