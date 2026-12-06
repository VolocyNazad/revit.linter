using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.ReferencePlaneUnused;

internal sealed class ReferencePlaneUnusedDiagnostic(IDocumentQueryService documentQueries)
    : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.ReferencePlaneUnused;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        bool constrained = ReferencingDimensions.IsConstrained(documentQueries, document, targetElement.Id);
        return DiagnosticFeedbacks.Of(constrained ? new(DiagnosticVerdict.Valid) : new(DiagnosticVerdict.NotValid));
    }
}
