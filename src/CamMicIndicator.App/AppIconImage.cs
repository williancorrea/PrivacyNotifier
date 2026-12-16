using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CamMicIndicator.Core.Apps;

namespace CamMicIndicator.App;

/// <summary>
/// Icon of an app in the panel (ATV-23). It shows <see cref="GenericIcon"/> at once and swaps it for the icon of the app
/// when the <see cref="IAppIconResolver{TImage}"/> finishes, so the panel never waits for the disk. The icon is asked
/// for in physical pixels of the current DPI, and again when the DPI changes, so it stays sharp.
/// </summary>
/// <remarks>
/// The resolver is an inherited attached property: the window sets it once (<see cref="SetResolver"/>) and every icon
/// inside it finds it. Every member must be called on the UI thread.
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "WPF control; the loading, the fallbacks and the cache are in AppIconResolver.")]
public sealed class AppIconImage : Image
{
    /// <summary>Width and height of the icon in DIPs.</summary>
    public const double DisplaySizeDips = 20;

    public static readonly DependencyProperty ResolverProperty = DependencyProperty.RegisterAttached(
        "Resolver",
        typeof(IAppIconResolver<BitmapSource>),
        typeof(AppIconImage),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, OnIconPropertyChanged));

    public static readonly DependencyProperty AppIdProperty = DependencyProperty.Register(
        nameof(AppId),
        typeof(string),
        typeof(AppIconImage),
        new PropertyMetadata(null, OnIconPropertyChanged));

    public static readonly DependencyProperty PackageFamilyNameProperty = DependencyProperty.Register(
        nameof(PackageFamilyName),
        typeof(string),
        typeof(AppIconImage),
        new PropertyMetadata(null, OnIconPropertyChanged));

    public static readonly DependencyProperty GenericIconProperty = DependencyProperty.Register(
        nameof(GenericIcon),
        typeof(ImageSource),
        typeof(AppIconImage),
        new PropertyMetadata(null, OnIconPropertyChanged));

    // Identifies the latest request: an icon that arrives after the item changed app (or DPI) is dropped.
    private int _request;

    public AppIconImage()
    {
        Width = DisplaySizeDips;
        Height = DisplaySizeDips;
        Stretch = Stretch.Uniform;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    /// <summary>App of the icon (see <see cref="Core.Domain.AppIds"/>).</summary>
    public string? AppId
    {
        get => (string?)GetValue(AppIdProperty);
        set => SetValue(AppIdProperty, value);
    }

    /// <summary>Package family name when the app is packaged; null otherwise.</summary>
    public string? PackageFamilyName
    {
        get => (string?)GetValue(PackageFamilyNameProperty);
        set => SetValue(PackageFamilyNameProperty, value);
    }

    /// <summary>Shown while the icon loads and when the app has none.</summary>
    public ImageSource? GenericIcon
    {
        get => (ImageSource?)GetValue(GenericIconProperty);
        set => SetValue(GenericIconProperty, value);
    }

    public static IAppIconResolver<BitmapSource>? GetResolver(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (IAppIconResolver<BitmapSource>?)element.GetValue(ResolverProperty);
    }

    public static void SetResolver(DependencyObject element, IAppIconResolver<BitmapSource>? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ResolverProperty, value);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Reload();
    }

    // The resolver is inherited by every element of the window: only the icons react to it.
    private static void OnIconPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AppIconImage image)
        {
            image.Reload();
        }
    }

    private void Reload()
    {
        var request = ++_request;
        Source = GenericIcon;

        var resolver = GetResolver(this);
        var appId = AppId;
        if (resolver is null || string.IsNullOrWhiteSpace(appId))
        {
            return;
        }

        var task = resolver.GetIconAsync(appId, PackageFamilyName, SizeInPixels());
        if (task.IsCompletedSuccessfully)
        {
            Apply(request, task.Result);
            return;
        }

        // The resolver never faults for a missing icon; the generic one simply stays.
        task.ContinueWith(
            t => Dispatcher.BeginInvoke(() => Apply(request, t.Result)),
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnRanToCompletion,
            TaskScheduler.Default);
    }

    private void Apply(int request, BitmapSource? icon)
    {
        if (request == _request && icon is not null)
        {
            Source = icon;
        }
    }

    private int SizeInPixels()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        return Math.Max(1, (int)Math.Ceiling(DisplaySizeDips * dpi.DpiScaleX));
    }
}
