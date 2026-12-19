using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;

namespace Revit.Linter.ElementContextMenu;

/// <summary>Ignores one check offered by the ignore group of the element context menu.</summary>
public abstract class ElementContextMenuIgnoreCommand : ElementContextMenuCommand
{
    /// <inheritdoc />
    protected sealed override void ExecuteAction(
        IElementContextMenuActions actions, ElementContextMenuActions available) =>
        ElementContextMenuActionExecutor.ApplyIgnore(actions, available, SlotIndex);
}
