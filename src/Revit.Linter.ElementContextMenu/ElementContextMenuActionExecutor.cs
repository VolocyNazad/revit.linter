using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;

namespace Revit.Linter.ElementContextMenu;

/// <summary>Dispatches a chosen element context menu slot to the fix or ignore action it shows.</summary>
internal static class ElementContextMenuActionExecutor
{
    internal const int ScopeCount = 3;

    public static void ApplyFix(
        IElementContextMenuActions actions, ElementContextMenuActions available, int slot)
    {
        if (!TryResolveSlot(slot, available.Fixes.Count, out int itemIndex, out ElementContextMenuScope scope))
            return;

        ElementContextMenuFix fix = available.Fixes[itemIndex];
        actions.ApplyFix(fix.DiagnosticCode, fix.Title, scope);
    }

    public static void ApplyIgnore(
        IElementContextMenuActions actions, ElementContextMenuActions available, int slot)
    {
        if (!TryResolveSlot(slot, available.Ignores.Count, out int itemIndex, out ElementContextMenuScope scope))
            return;

        actions.ApplyIgnore(available.Ignores[itemIndex].DiagnosticCode, scope);
    }

    private static bool TryResolveSlot(
        int slot, int itemCount, out int itemIndex, out ElementContextMenuScope scope)
    {
        itemIndex = -1;
        scope = default;
        if (slot < 0) return false;

        int index = slot / ScopeCount;
        if (index >= itemCount) return false;

        itemIndex = index;
        scope = (ElementContextMenuScope)(slot % ScopeCount);
        return true;
    }
}

