namespace Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;

/// <summary>Selects the findings a context menu action applies to.</summary>
public enum ElementContextMenuScope
{
    /// <summary>All findings of the check in the document of the selected elements.</summary>
    All = 0,

    /// <summary>Findings of the check whose target element belongs to the active view.</summary>
    ActiveView = 1,

    /// <summary>Findings of the check whose target element is selected in the active document.</summary>
    Selected = 2,
}

