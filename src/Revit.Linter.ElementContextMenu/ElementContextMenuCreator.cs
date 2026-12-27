#if AFTER2025
using Autodesk.Revit.UI;
using Microsoft.Extensions.Logging;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;

namespace Revit.Linter.ElementContextMenu;

/// <summary>Adds the fix and ignore groups with their scopes for the selected elements to the Revit context menu.</summary>
internal sealed class ElementContextMenuCreator(
    IElementContextMenuActions actions,
    ILogger? logger = null) : IContextMenuCreator
{
    public void BuildContextMenu(ContextMenu menu)
    {
        ElementContextMenuActions available;
        try
        {
            available = actions.GetActions();
        }
        catch (Exception exception)
        {
            logger?.LogError(exception, "Failed to collect the element context menu actions");
            return;
        }

        if (available.IsEmpty) return;

        try
        {
            AddActionMenu(
                menu,
                ElementContextMenuActionKind.Fix,
                available,
                available.FixMenuTitle,
                available.Fixes.Count,
                ElementContextMenuCommandCatalog.FixItemCount);
            AddActionMenu(
                menu,
                ElementContextMenuActionKind.Ignore,
                available,
                available.IgnoreMenuTitle,
                available.Ignores.Count,
                ElementContextMenuCommandCatalog.IgnoreItemCount);
        }
        catch (Exception exception)
        {
            logger?.LogError(exception, "Failed to add the Revit Linter items to the context menu");
        }
    }

    private void AddActionMenu(
        ContextMenu menu,
        ElementContextMenuActionKind kind,
        ElementContextMenuActions available,
        string groupTitle,
        int itemCount,
        int maxItemCount)
    {
        if (itemCount == 0) return;

        int count = Math.Min(itemCount, maxItemCount);
        if (itemCount > maxItemCount)
        {
            logger?.LogWarning(
                "The element context menu shows {ShownCount} of {ItemCount} entries: the command slot pool is full",
                count,
                itemCount);
        }

        ContextMenu groupMenu = new();
        for (int index = 0; index < count; index++)
        {
            ContextMenu scopeMenu = new();
            foreach (ElementContextMenuScopeOption scope in available.Scopes)
                scopeMenu.AddItem(CreateItem(scope.Title, GetCommandType(kind, index, scope.Scope)));
            groupMenu.AddItem(new SubMenuItem(GetItemTitle(kind, available, index), scopeMenu));
        }
        menu.AddItem(new SubMenuItem(groupTitle, groupMenu));
    }

    private static string GetItemTitle(
        ElementContextMenuActionKind kind, ElementContextMenuActions available, int index) =>
        kind is ElementContextMenuActionKind.Fix
            ? available.Fixes[index].Title
            : available.Ignores[index].Title;

    private static Type GetCommandType(ElementContextMenuActionKind kind, int itemIndex, ElementContextMenuScope scope)
    {
        int slot = itemIndex * ElementContextMenuCommandCatalog.ActionScopeCount + (int)scope;
        return kind is ElementContextMenuActionKind.Fix
            ? ElementContextMenuCommandCatalog.GetFixCommandType(slot)
            : ElementContextMenuCommandCatalog.GetIgnoreCommandType(slot);
    }

    private static CommandMenuItem CreateItem(string title, Type commandType) =>
        new(title, commandType.FullName ?? commandType.Name, ElementContextMenuCommandCatalog.AssemblyPath);
}
#endif


