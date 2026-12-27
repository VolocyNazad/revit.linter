namespace Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;

/// <summary>Describes one scope offered under a fix or ignore in the element context menu.</summary>
/// <param name="Scope">The scope the entry applies.</param>
/// <param name="Title">The localized scope title shown in the menu.</param>
public sealed record ElementContextMenuScopeOption(ElementContextMenuScope Scope, string Title);

