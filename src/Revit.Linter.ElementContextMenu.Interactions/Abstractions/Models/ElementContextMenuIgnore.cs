namespace Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;

/// <summary>Describes one check that can be ignored for the selected elements from the Revit context menu.</summary>
/// <param name="DiagnosticCode">The code of the check whose findings are ignored for the selected elements.</param>
/// <param name="Title">The localized menu item text.</param>
public sealed record ElementContextMenuIgnore(string DiagnosticCode, string Title);

