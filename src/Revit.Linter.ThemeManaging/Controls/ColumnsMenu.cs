using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Revit.Linter.ThemeManaging.Controls;

/// <summary>
/// The tool bar button that shows or hides the data columns of a table.
/// </summary>
/// <remarks>
/// The control exposes the column list, the reset action and its tooltip texts as dependency
/// properties, so the view supplies every value it shows and the shared template does not read the
/// pane view model through the data context.
/// </remarks>
#pragma warning disable S2094 // The shared control template owns the button and popup; the type only selects that template.
public sealed class ColumnsMenu : Control
{
    /// <summary>
    /// Identifies the <see cref="ItemsSource"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource),
        typeof(IEnumerable),
        typeof(ColumnsMenu),
        new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the <see cref="ResetCommand"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ResetCommandProperty = DependencyProperty.Register(
        nameof(ResetCommand),
        typeof(ICommand),
        typeof(ColumnsMenu),
        new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the <see cref="ResetText"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty ResetTextProperty = DependencyProperty.Register(
        nameof(ResetText),
        typeof(string),
        typeof(ColumnsMenu),
        new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the <see cref="Title"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ColumnsMenu),
        new FrameworkPropertyMetadata(null));

    /// <summary>
    /// Identifies the <see cref="Description"/> dependency property.
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(ColumnsMenu),
        new FrameworkPropertyMetadata(null));

    /// <summary>Gets or sets the columns listed in the popup.</summary>
    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Gets or sets the command that shows every column again.</summary>
    public ICommand? ResetCommand
    {
        get => (ICommand?)GetValue(ResetCommandProperty);
        set => SetValue(ResetCommandProperty, value);
    }

    /// <summary>Gets or sets the text of the command that shows every column again.</summary>
    public string? ResetText
    {
        get => (string?)GetValue(ResetTextProperty);
        set => SetValue(ResetTextProperty, value);
    }

    /// <summary>Gets or sets the tooltip title of the columns button.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the tooltip description of the columns button.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }
}
#pragma warning restore S2094
