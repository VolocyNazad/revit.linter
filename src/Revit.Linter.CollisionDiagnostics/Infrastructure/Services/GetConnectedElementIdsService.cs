using Revit.Linter.CollisionDiagnostics.Abstractions.Infrastructure.Services;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Extensions;
using Revit.Linter.DocumentQueries;
using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Sugar;

namespace Revit.Linter.CollisionDiagnostics.Infrastructure.Services;

// Connector references are read-only, so collecting them never leaves a transaction behind.
internal sealed class GetConnectedElementIdsService(IDocumentQueryService documentQueries)
    : IGetConnectedElementIdsService
{
    public HashSet<long> Execute(Element element, bool includeNestedFamilies = false)
        => documentQueries.GetOrCreate<HashSet<long>, (GetConnectedElementIdsService Self, Element Element, bool IncludeNestedFamilies)>(
            DocumentQueryKey.Create(
                element.Document, CollisionQuery.ConnectedElementIds.CacheName(), elementId: element.Id,
                argument: includeNestedFamilies ? "nested" : "direct"),
            (this, element, includeNestedFamilies),
            static state => state.Self.CollectIgnoredIds(state.Element, state.IncludeNestedFamilies));

    private HashSet<long> CollectIgnoredIds(Element element, bool includeNestedFamilies)
    {
        List<Element> connectedElements = [.. GetConnectedElements(element, includeNestedFamilies)];
        if (connectedElements.Count == 0) return [];

        Dictionary<long, HashSet<long>> insulationIdsByHostId = InsulationIdsByHostId(element.Document);
        HashSet<long> ids = [];
        HashSet<long> visitedIds = [];
        if (includeNestedFamilies)
        {
            FamilyTrees familyTrees = GetFamilyTrees(element.Document);
            foreach (Element connected in connectedElements)
            {
                IReadOnlyList<long> treeIds = familyTrees.TreeElementIds(connected);
                if (treeIds.Count == 0 || visitedIds.Contains(treeIds[0])) continue;

                foreach (long relatedId in treeIds)
                {
                    if (!visitedIds.Add(relatedId)) continue;
                    AddWithInsulation(relatedId, insulationIdsByHostId, ids);
                }
            }

            return ids;
        }

        foreach (Element connected in connectedElements)
        {
            long connectedId = connected.Id.Value();
            if (visitedIds.Add(connectedId))
                AddWithInsulation(connectedId, insulationIdsByHostId, ids);
        }

        return ids;
    }

    private FamilyTrees GetFamilyTrees(Document document) =>
        documentQueries.GetCached(
            document, null, CollisionQuery.FamilyTreeRoots, static () => new FamilyTrees());

    private static void AddWithInsulation(
        long elementId,
        Dictionary<long, HashSet<long>> insulationIdsByHostId,
        HashSet<long> ids)
    {
        ids.Add(elementId);
        if (insulationIdsByHostId.TryGetValue(elementId, out HashSet<long>? insulationIds))
            ids.UnionWith(insulationIds);
    }

    // Insulation and lining are separate elements placed on a connected run: their solids
    // overlap the run's joint by design exactly like the run itself. One scan per document
    // replaces the dependent-element query per connected element and target.
    private Dictionary<long, HashSet<long>> InsulationIdsByHostId(Document document) =>
        documentQueries.GetOrCreate<Dictionary<long, HashSet<long>>, Document>(
            DocumentQueryKey.Create(
                document, CollisionQuery.InsulationAndLiningIdsByHost.CacheName()),
            document,
            static currentDocument => CollectInsulationIdsByHostId(currentDocument));

    private static Dictionary<long, HashSet<long>> CollectInsulationIdsByHostId(Document document)
    {
        Dictionary<long, HashSet<long>> idsByHostId = [];
        foreach (InsulationLiningBase insulation in new FilteredElementCollector(document)
                     .OfClass(typeof(InsulationLiningBase))
                     .Cast<InsulationLiningBase>())
        {
            ElementId hostId = insulation.HostElementId;
            if (hostId == ElementId.InvalidElementId) continue;

            long hostIdValue = hostId.Value();
            if (!idsByHostId.TryGetValue(hostIdValue, out HashSet<long>? ids))
                idsByHostId[hostIdValue] = ids = [];
            ids.Add(insulation.Id.Value());
        }

        return idsByHostId;
    }

    private static IEnumerable<Element> GetConnectedElements(
        Element element, bool includeNestedFamilies)
    {
        foreach (Element source in ConnectionSources(element, includeNestedFamilies))
            foreach (Element connected in MepConnections.GetConnectedElements(source))
                yield return connected;
    }

    // Insulation and lining carry their own connectors, so the element's own connector set alone
    // does not reach the run it is placed on. The host supplies the joint that the insulation
    // would report against. With nested families enabled, every ancestor supplies its connectors
    // too, because a nested family may hold no connector of its own.
    private static IEnumerable<Element> ConnectionSources(Element element, bool includeNestedFamilies)
    {
        if (includeNestedFamilies)
            foreach (Element source in SelfAndAncestors(element))
                yield return source;
        else
            yield return element;

        if (element is not InsulationLiningBase { HostElementId: var hostId }) yield break;

        Element? host = element.Document.GetElement(hostId);
        if (host is null) yield break;

        if (includeNestedFamilies)
            foreach (Element source in SelfAndAncestors(host))
                yield return source;
        else
            yield return host;
    }

    private static IEnumerable<Element> SelfAndAncestors(Element element)
    {
        Element? current = element;
        while (current is not null)
        {
            yield return current;
            current = current is FamilyInstance instance ? instance.SuperComponent : null;
        }
    }
}
