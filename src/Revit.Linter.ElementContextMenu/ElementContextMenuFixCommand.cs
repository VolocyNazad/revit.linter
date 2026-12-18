using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;

namespace Revit.Linter.ElementContextMenu;

/// <summary>Applies one fix offered by the fix group of the element context menu.</summary>
public abstract class ElementContextMenuFixCommand : ElementContextMenuCommand
{
    /// <inheritdoc />
    protected sealed override void ExecuteAction(
        IElementContextMenuActions actions, ElementContextMenuActions available) =>
        ElementContextMenuActionExecutor.ApplyFix(actions, available, SlotIndex);
}
