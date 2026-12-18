namespace Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;

/// <summary>Describes the entries the Revit context menu builds for the selected elements.</summary>
/// <param name="FixMenuTitle">The localized title of the fix group.</param>
/// <param name="Fixes">The unique fixes available for the selected elements, in menu order.</param>
/// <param name="IgnoreMenuTitle">The localized title of the ignore group.</param>
/// <param name="Ignores">The unique checks that can be ignored for the selected elements, in menu order.</param>
/// <param name="Scopes">The scopes offered under every fix and ignore entry.</param>
public sealed record ElementContextMenuActions(
    string FixMenuTitle,
    IReadOnlyList<ElementContextMenuFix> Fixes,
    string IgnoreMenuTitle,
    IReadOnlyList<ElementContextMenuIgnore> Ignores,
    IReadOnlyList<ElementContextMenuScopeOption> Scopes)
{
    /// <summary>Gets whether the context menu has nothing to add.</summary>
    public bool IsEmpty => Fixes.Count == 0 && Ignores.Count == 0;
}

