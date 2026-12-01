using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>Describes the view a document fix asks the user to choose before it changes the document.</summary>
/// <remarks>
/// The caller shows the view list before it opens the transaction, so a cancelled choice changes
/// nothing. A fix that implements this interface asks for the choice instead of a confirmation.
/// </remarks>
public interface IDocumentFixViewChoice
{
    /// <summary>Gets the text that explains what the chosen view is used for.</summary>
    string ChoiceMessage { get; }

    /// <summary>Gets the label of the view list.</summary>
    string ChoiceSelectLabel { get; }

    /// <summary>Gets the label of the button that applies the fix.</summary>
    string ChoiceButtonText { get; }

    /// <summary>Gets the views the document accepts for this fix, in display order.</summary>
    /// <param name="targetDocument">The document the fix will change.</param>
    /// <returns>The identifiers of the views the user can choose from.</returns>
    IReadOnlyList<ElementId> GetViewIds(Document targetDocument);

    /// <summary>Applies the fix with the chosen view.</summary>
    /// <param name="targetDocument">The document to modify.</param>
    /// <param name="viewId">The view the user chose.</param>
    /// <returns><see langword="true"/> when the fix was applied.</returns>
    bool Execute(Document targetDocument, ElementId viewId);
}
