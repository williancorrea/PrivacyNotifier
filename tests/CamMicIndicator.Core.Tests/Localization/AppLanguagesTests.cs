using CamMicIndicator.Core.Localization;

namespace CamMicIndicator.Core.Tests.Localization;

public class AppLanguagesTests
{
    public static TheoryData<string> AllChoices => ChoiceData(_ => true);

    public static TheoryData<string> AllLanguages => ChoiceData(c => c != AppLanguages.System);

    [Fact]
    public void Given_Choices_When_Read_Then_SystemFirstThenLanguagesInNameOrder()
    {
        Assert.Equal(
            [
                "",
                "id", "cs", "da", "de", "en", "es", "fr", "it", "hu", "nl", "nb", "pl", "pt-BR", "pt-PT", "ro", "fi",
                "sv", "vi", "tr",
                "ru", "uk", "he", "ar", "ko", "ja", "zh-Hans", "zh-Hant",
            ],
            AppLanguages.Choices);
        Assert.Empty(AppLanguages.System);
    }

    [Theory]
    [MemberData(nameof(AllChoices))]
    public void Given_Choice_When_IsChoice_Then_True(string language)
    {
        Assert.True(AppLanguages.IsChoice(language));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("EN")]
    [InlineData("pt-br")]
    [InlineData("el")]
    [InlineData("en-US")]
    [InlineData("zh")]
    [InlineData(" ")]
    public void Given_NotAChoice_When_IsChoice_Then_False(string? language)
    {
        Assert.False(AppLanguages.IsChoice(language));
    }

    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void Given_ExplicitChoice_When_Resolve_Then_ChoiceWins(string setting)
    {
        var windows = setting == "en" ? "pt-BR" : "en-US";

        Assert.Equal(setting, AppLanguages.Resolve(setting, windows));
        Assert.Equal(setting, AppLanguages.Resolve(setting, string.Empty));
        Assert.Equal(setting, AppLanguages.Resolve(setting, null));
    }

    [Theory]
    [MemberData(nameof(AllLanguages))]
    public void Given_WindowsLanguageEqualToAChoice_When_ResolveFollowingWindows_Then_ThatChoice(string language)
    {
        Assert.Equal(language, AppLanguages.Resolve(AppLanguages.System, language));
    }

    [Theory]
    [InlineData("", "es-ES", "es")]
    [InlineData(null, "pt-BR", "pt-BR")]
    [InlineData("el", "en-US", "en")]
    [InlineData("el", "fr-FR", "fr")]
    [InlineData("EN", "es-MX", "es")]
    public void Given_EmptyNullOrUnknownSetting_When_Resolve_Then_FollowsWindows(string? setting, string windows, string expected)
    {
        Assert.Equal(expected, AppLanguages.Resolve(setting, windows));
    }

    [Theory]
    [InlineData("id-ID", "id")]
    [InlineData("cs-CZ", "cs")]
    [InlineData("da-DK", "da")]
    [InlineData("de-AT", "de")]
    [InlineData("en-US", "en")]
    [InlineData("en", "en")]
    [InlineData("es-ES", "es")]
    [InlineData("es-MX", "es")]
    [InlineData("ES-ar", "es")]
    [InlineData("fr-FR", "fr")]
    [InlineData("fr-CA", "fr")]
    [InlineData("it-IT", "it")]
    [InlineData("hu-HU", "hu")]
    [InlineData("nl-BE", "nl")]
    [InlineData("nb-NO", "nb")]
    [InlineData("no", "nb")]
    [InlineData("nn-NO", "nb")]
    [InlineData("pl-PL", "pl")]
    [InlineData("pt", "pt-BR")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("PT-br", "pt-BR")]
    [InlineData("pt-PT", "pt-PT")]
    [InlineData("pt-AO", "pt-PT")]
    [InlineData("ro-MD", "ro")]
    [InlineData("fi-FI", "fi")]
    [InlineData("sv-SE", "sv")]
    [InlineData("vi-VN", "vi")]
    [InlineData("tr-TR", "tr")]
    [InlineData("ru-RU", "ru")]
    [InlineData("uk-UA", "uk")]
    [InlineData("he-IL", "he")]
    [InlineData("ar-SA", "ar")]
    [InlineData("ko-KR", "ko")]
    [InlineData("ja-JP", "ja")]
    [InlineData("zh", "zh-Hans")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("zh-SG", "zh-Hans")]
    [InlineData("zh-Hans", "zh-Hans")]
    [InlineData("zh-Hans-CN", "zh-Hans")]
    [InlineData("zh-Hans-HK", "zh-Hans")]
    [InlineData("zh-TW", "zh-Hant")]
    [InlineData("zh-HK", "zh-Hant")]
    [InlineData("zh-MO", "zh-Hant")]
    [InlineData("zh-Hant", "zh-Hant")]
    [InlineData("zh-Hant-TW", "zh-Hant")]
    [InlineData("el-GR", "en")]
    [InlineData("sk", "en")]
    [InlineData("", "en")]
    [InlineData(null, "en")]
    public void Given_WindowsLanguage_When_ResolveFollowingWindows_Then_MapsToSupportedLanguage(string? windows, string expected)
    {
        Assert.Equal(expected, AppLanguages.Resolve(AppLanguages.System, windows));
    }

    private static TheoryData<string> ChoiceData(Func<string, bool> filter)
    {
        var data = new TheoryData<string>();
        foreach (var choice in AppLanguages.Choices.Where(filter))
        {
            data.Add(choice);
        }

        return data;
    }
}
