using Revit.Linter.CollisionDiagnostics.Abstractions.Infrastructure.Services;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Extensions;
using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.CollisionDiagnostics.Infrastructure.Services;

// Derived from the shared cached geometry, so solids never trigger a second geometry calculation.
// An element without geometry yields no solids: it cannot intersect anything, so callers treat it as valid.
internal sealed class GetElementGeometryService(IDocumentQueryService documentQueries)
    : IGetElementGeometryService
{
    public IReadOnlyCollection<Solid> Execute(Element element, View? view) =>
        documentQueries.GetOrCreate<IReadOnlyCollection<Solid>, (IDocumentQueryService Queries, Element Element, View? View)>(
            DocumentQueryKey.Create(
                element.Document, CollisionQuery.ElementSolids.CacheName(), view, element.Id),
            (documentQueries, element, view),
            static state => state.Queries.GetGeometry(state.Element, state.View)?.GetSolids()
                ?? (IReadOnlyCollection<Solid>)[]);
}