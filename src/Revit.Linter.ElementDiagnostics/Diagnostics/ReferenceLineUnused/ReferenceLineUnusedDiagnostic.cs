using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.ReferenceLineUnused;

internal sealed class ReferenceLineUnusedDiagnostic(IDocumentQueryService documentQueries)
    : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.ReferenceLineUnused;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        bool constrained = ReferencingDimensions.IsConstrained(documentQueries, document, targetElement.Id);
        return DiagnosticFeedbacks.Of(constrained ? new(DiagnosticVerdict.Valid) : new(DiagnosticVerdict.NotValid));
    }
}
