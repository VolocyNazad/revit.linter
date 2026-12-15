using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.PurgeableElementUnused;

internal sealed class PurgeableElementUnusedDiagnostic(IDocumentQueryService documentQueries)
    : IElementDiagnostic
{
    private const string UnusedElementIdsQuery = "element-diagnostics:purgeable-unused-ids";

    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.PurgeableElementUnused;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        IReadOnlyCollection<ElementId> unusedIds =
            documentQueries.GetOrCreate<IReadOnlyCollection<ElementId>, Document>(
                DocumentQueryKey.Create(document, UnusedElementIdsQuery),
                document,
                static currentDocument => PurgeableElementIds.GetIds(currentDocument));
        return DiagnosticFeedbacks.Of(unusedIds.Contains(targetElement.Id)
            ? DiagnosticVerdict.NotValid
            : DiagnosticVerdict.Valid);
    }
}
