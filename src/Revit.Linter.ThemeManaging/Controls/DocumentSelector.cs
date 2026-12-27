using System.Windows.Controls;

namespace Revit.Linter.ThemeManaging.Controls;

/// <summary>
/// The radio list that chooses the open document shown by a report pane.
/// </summary>
/// <remarks>
/// The shared style supplies the radio item template, the display member and the selected value path.
/// The view sets the items, the selected value and the tooltip texts explicitly on the control.
/// </remarks>
#pragma warning disable S2094 // The shared style owns the list presentation; the type selects that style.
public sealed class DocumentSelector : ListBox
{
}
#pragma warning restore S2094
