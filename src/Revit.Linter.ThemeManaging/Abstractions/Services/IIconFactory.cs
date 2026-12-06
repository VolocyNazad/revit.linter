using Revit.Linter.ThemeManaging.Controls;
using System.Windows.Media;

namespace Revit.Linter.ThemeManaging.Abstractions.Services;

/// <summary>
/// Draws an add-in icon as a bitmap for a host control that cannot show a WPF element, such as a Revit
/// ribbon button.
/// </summary>
/// <remarks>
/// The icon is drawn in the accent color of the current theme and in the physical pixels of the current
/// display scale, so a high-DPI screen shows it without stretching the bitmap. A host that keeps the drawn
/// icons must call <see cref="Create"/> again after the theme changes.
/// </remarks>
public interface IIconFactory
{
    /// <summary>
    /// Draws an icon in the accent color of the current theme.
    /// </summary>
    /// <param name="kind">The icon to draw.</param>
    /// <param name="pixelSize">The width and the height of the bitmap in pixels.</param>
    /// <returns>A frozen bitmap that does not need a WPF visual tree to be shown.</returns>
    ImageSource Create(IconKind kind, int pixelSize);
}
