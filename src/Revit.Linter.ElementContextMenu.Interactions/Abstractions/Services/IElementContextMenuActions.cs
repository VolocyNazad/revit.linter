using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;

namespace Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;

/// <summary>Supplies the fixes and ignores that the Revit context menu offers for the selected elements.</summary>
/// <remarks>
/// The actions come from the findings the report currently shows for the selected elements of the active
/// document; the menu never runs checks. Every member reads the active document and the current selection,
/// so it must be called in a valid Revit API context.
/// </remarks>
public interface IElementContextMenuActions
{
    /// <summary>Gets the localized title of the top-level diagnostics menu.</summary>
    /// <remarks>Revit shows the string passed to <c>RegisterContextMenu</c> as the submenu title.</remarks>
    string MenuTitle { get; }

    /// <summary>Gets the fixes, ignores and scopes available for the selected elements.</summary>
    /// <returns>
    /// The action lists with their localized titles and the scopes offered under each entry, or an empty
    /// result when the selection has no findings or the report is not available.
    /// </returns>
    ElementContextMenuActions GetActions();

    /// <summary>Applies one fix to the findings of its check in the chosen scope.</summary>
    /// <param name="diagnosticCode">The code of the check whose finding the fix corrects.</param>
    /// <param name="fixTitle">The localized fix title as returned by <see cref="GetActions"/>.</param>
    /// <param name="scope">The scope of the findings the fix applies to.</param>
    /// <remarks>
    /// The fix asks for its confirmation, runs in one transaction in the calling Revit API context and
    /// reports its result through the fix list and the report, the same way the finding menu does.
    /// </remarks>
    void ApplyFix(string diagnosticCode, string fixTitle, ElementContextMenuScope scope);

    /// <summary>Ignores one check for its findings in the chosen scope.</summary>
    /// <param name="diagnosticCode">The code of the check to ignore.</param>
    /// <param name="scope">The scope of the findings the ignore applies to.</param>
    /// <remarks>
    /// The ignore is stored in the active document in one transaction and reports its result through the
    /// fix list, the same way the finding menu does.
    /// </remarks>
    void ApplyIgnore(string diagnosticCode, ElementContextMenuScope scope);
}

