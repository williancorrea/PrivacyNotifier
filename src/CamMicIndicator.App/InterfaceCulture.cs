using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace CamMicIndicator.App;

/// <summary>
/// Applies the language of the interface (ATV-35) to the windows and menus: the right-to-left layout of Arabic and Hebrew,
/// and the language that picks the right glyphs of the Chinese, Japanese and Korean characters. The floating icon stays
/// out: it is a drawing, the same in every language.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Only sets WPF properties from the UI culture.")]
internal static class InterfaceCulture
{
    public static bool IsRightToLeft => CultureInfo.CurrentUICulture.TextInfo.IsRightToLeft;

    /// <summary>For a window, call it before the handle is created, so the title bar is mirrored too.</summary>
    public static void Apply(FrameworkElement element)
    {
        element.FlowDirection = IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        element.Language = XmlLanguage.GetLanguage(CultureInfo.CurrentUICulture.Name);
    }
}
