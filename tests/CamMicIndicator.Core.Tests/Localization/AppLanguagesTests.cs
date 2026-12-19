using CamMicIndicator.Core.Localization;

namespace CamMicIndicator.Core.Tests.Localization;

public class AppLanguagesTests
{
    [Fact]
    public void Given_Choices_When_Read_Then_SystemFirstThenPortugueseEnglishSpanish()
    {
        Assert.Equal(["", "pt-BR", "en", "es"], AppLanguages.Choices);
        Assert.Empty(AppLanguages.System);
    }

    [Theory]
    [InlineData("")]
    [InlineData("pt-BR")]
    [InlineData("en")]
    [InlineData("es")]
    public void Given_Choice_When_IsChoice_Then_True(string language)
    {
        Assert.True(AppLanguages.IsChoice(language));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("EN")]
    [InlineData("pt-br")]
    [InlineData("fr")]
    [InlineData("en-US")]
    [InlineData(" ")]
    public void Given_NotAChoice_When_IsChoice_Then_False(string? language)
    {
        Assert.False(AppLanguages.IsChoice(language));
    }

    [Theory]
    [InlineData("pt-BR", "en-US", "pt-BR")]
    [InlineData("en", "pt-BR", "en")]
    [InlineData("es", "en-US", "es")]
    [InlineData("en", "", "en")]
    public void Given_ExplicitChoice_When_Resolve_Then_ChoiceWins(string setting, string windows, string expected)
    {
        Assert.Equal(expected, AppLanguages.Resolve(setting, windows));
    }

    [Theory]
    [InlineData("", "es-ES", "es")]
    [InlineData(null, "pt-BR", "pt-BR")]
    [InlineData("fr", "en-US", "en")]
    [InlineData("EN", "es-MX", "es")]
    public void Given_EmptyNullOrUnknownSetting_When_Resolve_Then_FollowsWindows(string? setting, string windows, string expected)
    {
        Assert.Equal(expected, AppLanguages.Resolve(setting, windows));
    }

    [Theory]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("pt-PT", "pt-BR")]
    [InlineData("pt", "pt-BR")]
    [InlineData("es-ES", "es")]
    [InlineData("es-MX", "es")]
    [InlineData("ES-ar", "es")]
    [InlineData("en-US", "en")]
    [InlineData("en", "en")]
    [InlineData("fr-FR", "en")]
    [InlineData("", "en")]
    [InlineData(null, "en")]
    [InlineData("zh-Hans-CN", "en")]
    public void Given_WindowsLanguage_When_ResolveFollowingWindows_Then_MapsToSupportedLanguage(string? windows, string expected)
    {
        Assert.Equal(expected, AppLanguages.Resolve(AppLanguages.System, windows));
    }
}
