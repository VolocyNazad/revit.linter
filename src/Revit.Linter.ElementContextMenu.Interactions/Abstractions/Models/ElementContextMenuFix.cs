namespace Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;

/// <summary>Describes one fix offered for the selected elements in the Revit context menu.</summary>
/// <param name="DiagnosticCode">The code of the check whose finding the fix corrects.</param>
/// <param name="Title">The localized fix title shown in the menu.</param>
public sealed record ElementContextMenuFix(string DiagnosticCode, string Title);

