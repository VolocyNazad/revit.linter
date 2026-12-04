using Revit.Linter.ThemeManaging.Abstractions.Services;
using Revit.Linter.ThemeManaging.Controls;
using Revit.Linter.ThemeManaging.Resources;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Revit.Linter.ThemeManaging.Services;

/// <summary>
/// Draws the add-in icons in the accent color of the current theme.
/// </summary>
/// <remarks>
/// The drawn bitmaps are kept per icon, size, theme and display scale. The cache is dropped when the
/// theme or the display scale changes, so it holds the icons of one theme at a time.
/// </remarks>
internal sealed class IconFactory : IIconFactory
{
    private const string AccentKey = "LinterAccentBrush";

    private readonly Dictionary<(IconKind Kind, int PixelSize), ImageSource> _images = [];
    private readonly IThemeService _themeService;
    private bool _isDarkTheme;
    private double _displayScale = GetDisplayScale();

    /// <summary>
    /// Initializes the factory against the theme that is currently in effect.
    /// </summary>
    /// <param name="themeService">The service that reports the theme in effect.</param>
    public IconFactory(IThemeService themeService)
    {
        _themeService = themeService;
        _isDarkTheme = themeService.IsDarkTheme;
    }

    /// <inheritdoc />
    public ImageSource Create(IconKind kind, int pixelSize)
    {
        double displayScale = GetDisplayScale();
        if (_isDarkTheme != _themeService.IsDarkTheme || Math.Abs(_displayScale - displayScale) > 0.001)
        {
            _isDarkTheme = _themeService.IsDarkTheme;
            _displayScale = displayScale;
            _images.Clear();
        }

        if (_images.TryGetValue((kind, pixelSize), out ImageSource? cached)) return cached;

        ImageSource image = Render(kind, pixelSize, Accent(_isDarkTheme), displayScale);
        _images[(kind, pixelSize)] = image;
        return image;
    }

    /// <summary>
    /// Gets the scale of the display, where 1.0 is 96 dots per inch.
    /// </summary>
    /// <remarks>
    /// An icon is drawn in physical pixels at this scale and carries the matching DPI, so the host sees
    /// the requested logical size and a high-DPI screen shows it without stretching the bitmap.
    /// </remarks>
    private static double GetDisplayScale()
    {
        try
        {
            return VisualTreeHelper.GetDpi(new Image()).DpiScaleX;
        }
        catch (InvalidOperationException)
        {
            return 1.0;
        }
    }

    private static ImageSource Render(IconKind kind, int pixelSize, Brush foreground, double displayScale)
    {
        var icon = new PathIcon
        {
            Kind = kind,
            Foreground = foreground,
            Width = pixelSize,
            Height = pixelSize
        };
        var size = new Size(pixelSize, pixelSize);
        icon.Measure(size);
        icon.Arrange(new Rect(size));
        icon.UpdateLayout();

        int bitmapSize = Math.Max(1, (int)Math.Round(pixelSize * displayScale));
        double dpi = 96.0 * bitmapSize / pixelSize;
        var bitmap = new RenderTargetBitmap(bitmapSize, bitmapSize, dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(icon);
        bitmap.Freeze();
        return bitmap;
    }

    private static Brush Accent(bool isDarkTheme)
    {
        ResourceDictionary palette = isDarkTheme ? new DarkPalette() : new LightPalette();
        return (Brush)palette[AccentKey];
    }
}
