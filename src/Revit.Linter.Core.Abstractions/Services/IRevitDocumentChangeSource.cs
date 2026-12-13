namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>Describes one document change with the elements and transactions it touched.</summary>
/// <param name="DocumentTitle">The title of the changed document.</param>
/// <param name="IsUndo">Whether the change came from an Undo operation.</param>
/// <param name="TransactionNames">The names of the transactions the change covers.</param>
/// <param name="ModifiedElementIds">The text values of the elements the change modified.</param>
public sealed record RevitDocumentChange(
    string DocumentTitle,
    bool IsUndo,
    IReadOnlyList<string> TransactionNames,
    IReadOnlyList<string> ModifiedElementIds);

/// <summary>Publishes document changes with their details to view models that need more than the event type.</summary>
public interface IRevitDocumentChangeSource
{
    /// <summary>Occurs after Revit changed a document, on the Revit thread.</summary>
    event Action<RevitDocumentChange>? DocumentChanged;
}
