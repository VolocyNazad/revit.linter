using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>An element diagnostic that stops at a safe point when the run is cancelled.</summary>
/// <remarks>
/// A check that runs for seconds implements this interface in addition to <see cref="IElementDiagnostic"/>. The
/// run calls the overload with its token, and the check observes the token between its own steps, for example
/// between two probes, so it stops without leaving a transaction open. A check that does not implement the
/// interface still runs to the end when the user stops the run.
/// </remarks>
public interface ICancellableElementDiagnostic
{
    /// <summary>Evaluates an element and observes the run cancellation.</summary>
    /// <param name="document">The document that owns the element.</param>
    /// <param name="view">The view that scoped the run, or <see langword="null"/> for document-wide execution.</param>
    /// <param name="targetElement">The element to evaluate.</param>
    /// <param name="cancellationToken">The token that asks the run to stop.</param>
    /// <returns>The results for the element, in the order the check reports them.</returns>
    /// <exception cref="System.OperationCanceledException">The token was cancelled at a safe point.</exception>
    IReadOnlyList<DiagnosticFeedback> Execute(
        Document document, View? view, Element targetElement, CancellationToken cancellationToken);
}
