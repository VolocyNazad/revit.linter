using Revit.Linter.ThemeManaging.Abstractions.Services;
using Revit.Linter.ThemeManaging.Controls;
using Revit.Linter.ThemeManaging.Resources;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Revit.Linter.ThemeManaging.Services;

/// <summary>
/// Draws the add-in icons in the accent color of the current theme.
/// </summary>
/// <remarks>
/// The drawn bitmaps are kept per icon, size and theme. The cache is dropped when the theme changes, so
/// it holds the icons of one theme at a time.
/// </remarks>
internal sealed class IconFactory : IIconFactory
{
    private const string AccentKey = "LinterAccentBrush";

    private readonly Dictionary<(IconKind Kind, int PixelSize), ImageSource> _images = [];
    private readonly IThemeService _themeService;
    private bool _isDarkTheme;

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
        if (_isDarkTheme != _themeService.IsDarkTheme)
        {
            _isDarkTheme = _themeService.IsDarkTheme;
            _images.Clear();
        }

        if (_images.TryGetValue((kind, pixelSize), out ImageSource? cached)) return cached;

        ImageSource image = Render(kind, pixelSize, Accent(_isDarkTheme));
        _images[(kind, pixelSize)] = image;
        return image;
    }

    private static ImageSource Render(IconKind kind, int pixelSize, Brush foreground)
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

        var bitmap = new RenderTargetBitmap(pixelSize, pixelSize, 96, 96, PixelFormats.Pbgra32);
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
