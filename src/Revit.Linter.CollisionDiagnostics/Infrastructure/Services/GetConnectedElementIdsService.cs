using Revit.Linter.CollisionDiagnostics.Abstractions.Infrastructure.Services;
using Revit.Linter.DocumentQueries;
using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Sugar;

namespace Revit.Linter.CollisionDiagnostics.Infrastructure.Services;

// Connector references are read-only, so collecting them never leaves a transaction behind.
internal sealed class GetConnectedElementIdsService(IDocumentQueryService documentQueries)
    : IGetConnectedElementIdsService
{
    // Insulation and lining are separate elements placed on a connected run: their solids
    // overlap the run's joint by design exactly like the run itself.
    private static readonly ElementFilter InsulationAndLiningFilter =
        new ElementClassFilter(typeof(InsulationLiningBase));

    public HashSet<long> Execute(Element element)
        => documentQueries.GetOrCreate(
            DocumentQueryKey.Create(
                element.Document, CollisionQuery.ConnectedElementIds.CacheName(), elementId: element.Id),
            () => CollectIgnoredIds(element));

    private static HashSet<long> CollectIgnoredIds(Element element)
    {
        HashSet<long> ids = [];
        foreach (Element connected in GetConnectedElements(element))
        {
            ids.Add(connected.Id.Value());
            foreach (ElementId dependentId in connected.GetDependentElements(InsulationAndLiningFilter))
                ids.Add(dependentId.Value());
        }

        return ids;
    }

    // Insulation and lining carry their own connectors, so the element's own connector set alone
    // does not reach the run it is placed on. The host supplies the joint that the insulation
    // would report against.
    private static IEnumerable<Element> GetConnectedElements(Element element)
    {
        if (element is InsulationLiningBase { HostElementId: var hostId })
        {
            Element? host = element.Document.GetElement(hostId);
            if (host is not null)
                foreach (Element connected in MepConnections.GetConnectedElements(host))
                    yield return connected;
        }

        foreach (Element connected in MepConnections.GetConnectedElements(element))
            yield return connected;
    }
}
