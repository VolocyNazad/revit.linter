using Revit.Linter.Diagnostic.Abstractions.Models;

namespace Revit.Linter.Diagnostic.Abstractions.Services;

/// <summary>
/// Executes registered diagnostics and publishes reports for invalid results.
/// </summary>
/// <remarks>
/// A diagnostic that throws does not stop the others. Its failure is logged once and published as an
/// <see cref="DiagnosticSeverity.Error"/> report under the diagnostic's code with the document as target;
/// an element diagnostic stops at its first failure. The operation then returns
/// <see cref="DiagnosticServiceResult.Failed"/> although the reports of the remaining diagnostics are complete.
/// </remarks>
public interface IDiagnosticService
{
    /// <summary>
    /// Executes document diagnostics and element diagnostics for the specified elements.
    /// </summary>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="elementIds">The identifiers of elements to diagnose.</param>
    /// <param name="view">The optional view context supplied to element diagnostics.</param>
    /// <param name="includeDocumentDiagnostics">
    /// Whether the document diagnostics run too. A caller that refreshes the result of a model change can
    /// keep them for a separate, less frequent run.
    /// </param>
    /// <param name="includeIgnored">
    /// Whether findings hidden by the ignore list are produced and marked as ignored.
    /// </param>
    /// <returns>The outcome of the diagnostic operation.</returns>
    DiagnosticServiceResult Execute(
        Document document, IEnumerable<ElementId> elementIds, View? view = null,
        bool includeDocumentDiagnostics = true, bool includeIgnored = false);

    /// <summary>
    /// Executes document diagnostics and element diagnostics for elements collected from the document or view.
    /// </summary>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="view">The optional view that limits element collection and supplies diagnostic context.</param>
    /// <returns>The outcome of the diagnostic operation.</returns>
    DiagnosticServiceResult Execute(Document document, View? view = null);

    /// <summary>
    /// Executes only the document diagnostics of the document.
    /// </summary>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="includeIgnored">
    /// Whether findings hidden by the ignore list are produced and marked as ignored.
    /// </param>
    /// <returns>The outcome of the diagnostic operation.</returns>
    DiagnosticServiceResult ExecuteDocumentDiagnostics(Document document, bool includeIgnored = false);

    /// <summary>
    /// Executes document diagnostics and element diagnostics and keeps their findings instead of publishing them.
    /// </summary>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="view">The optional view that limits element collection and supplies diagnostic context.</param>
    /// <returns>The findings of the run, including the failure reports of failed checks.</returns>
    /// <remarks>
    /// The report panes receive nothing, so a caller that owns the findings, such as a batch check of saved
    /// documents, leaves the findings of the active document untouched. Run durations are not recorded, because
    /// the checks pane shows the durations of the active document only. The returned reports carry the document
    /// and its elements; read what is needed before the document is closed.
    /// </remarks>
    DiagnosticCollection Collect(Document document, View? view = null);

    /// <summary>
    /// Executes only diagnostics and elements with an ignore entry and keeps the findings they would report.
    /// </summary>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="view">The optional view that limits element collection and supplies diagnostic context.</param>
    /// <returns>
    /// The ignored findings, each marked with <see cref="Revit.Linter.DiagnosticReportProvider.Abstractions.Models.DiagnosticReport.IsIgnored"/>.
    /// </returns>
    /// <remarks>
    /// The report panes use this pass on demand when the user shows ignored findings, so a normal run never
    /// pays for diagnostics and elements that are ignored. On-demand checks are left out: toggling the view
    /// must not start a check that takes minutes or changes the model. Run durations are not recorded.
    /// </remarks>
    DiagnosticCollection CollectIgnored(Document document, View? view = null);

    /// <summary>
    /// Starts a run that executes one diagnostic per step and publishes its findings to the report panes.
    /// </summary>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="view">The optional view that limits element collection and supplies diagnostic context.</param>
    /// <param name="includeIgnored">Whether findings hidden by the ignore list are produced and marked as ignored.</param>
    /// <returns>The run, which owns the catalog snapshot until it is disposed.</returns>
    /// <remarks>
    /// A caller that keeps the user interface responsive executes the steps in a Revit API context, for example
    /// in one idle event per step, and disposes the run when it stops. The steps are stateful and must run on the
    /// thread that created the run. A run disposed before it completes leaves the remaining diagnostics
    /// unexecuted, and the findings it already published stay in the report.
    /// </remarks>
    IDiagnosticRun CreateRun(Document document, View? view = null, bool includeIgnored = false);
}
