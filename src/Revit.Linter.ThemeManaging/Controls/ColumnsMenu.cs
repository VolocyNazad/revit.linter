using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

using VolocyNazad.Wpf.DependencyProperties;

namespace Revit.Linter.ThemeManaging.Controls;

/// <summary>
/// The tool bar button that shows or hides the data columns of a table.
/// </summary>
/// <remarks>
/// The control exposes the column list, the reset action and its tooltip texts as dependency
/// properties, so the view supplies every value it shows and the shared template does not read the
/// pane view model through the data context.
/// </remarks>
[GenerateDependencyProperty<IEnumerable>(
    "ItemsSource",
    IsNullable = true,
    PropertyXmlDocumentation = "Gets or sets the columns listed in the popup.")]
[GenerateDependencyProperty<ICommand>(
    "ResetCommand",
    IsNullable = true,
    PropertyXmlDocumentation = "Gets or sets the command that shows every column again.")]
[GenerateDependencyProperty<string>(
    "ResetText",
    IsNullable = true,
    PropertyXmlDocumentation = "Gets or sets the text of the command that shows every column again.")]
[GenerateDependencyProperty<string>(
    "Title",
    IsNullable = true,
    PropertyXmlDocumentation = "Gets or sets the tooltip title of the columns button.")]
[GenerateDependencyProperty<string>(
    "Description",
    IsNullable = true,
    PropertyXmlDocumentation = "Gets or sets the tooltip description of the columns button.")]
public sealed partial class ColumnsMenu : Control
{
}
