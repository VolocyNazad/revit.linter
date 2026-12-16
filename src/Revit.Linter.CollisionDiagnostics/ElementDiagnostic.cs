using Microsoft.Extensions.Logging;
using Revit.Linter.CollisionDiagnostics.Abstractions.Infrastructure.Services;
using Revit.Linter.CollisionDiagnostics.Infrastructure;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Extensions;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Spatial;
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Linter.Languages.Factories;
using Revit.Sugar;

namespace Revit.Linter.CollisionDiagnostics;

/// <summary>
/// Checks one element for volumetric collisions against the elements selected by <c>Take</c>.
/// </summary>
/// <remarks>
/// The check runs in four phases per target element:
/// <para><b>1. Selection.</b> Read the target solids; an element without solids is valid.
/// Resolve the target group from the partitioning by the <c>GroupBy</c> formula.</para>
/// <para><b>2. Broad phase.</b> Query the spatial index of that group and keep only the candidates
/// whose bounding boxes may overlap the target box, instead of scanning the whole group.</para>
/// <para><b>3. Narrow phase.</b> For each candidate except the target itself: exact bounding-box
/// overlap, then the solid Boolean intersection. A rejected Boolean operation does not make the pair a
/// collision, because Revit also rejects it for coincident faces and edges of elements that only touch;
/// such a pair is kept as unverified.</para>
/// <para><b>4. Reporting.</b> Collect every intersecting element, sorted by identifier for a
/// deterministic report; no intersecting or unverified elements means valid. A target whose only
/// candidates are unverified is reported with its own message, which says that the overlap could not
/// be determined instead of claiming a collision.</para>
/// <para>Solids, bounding boxes, groups, spatial indexes and pair intersections are all cached,
/// so the expensive steps run once per group and once per unordered element pair even though
/// every element is checked as a target in both directions.</para>
/// <para>When link checks are enabled, loaded Revit links contribute read-only candidates through
/// <see cref="LinkedModelCollisions"/>: their hits stay text-only in the report message without
/// entering the dependency list.</para>
/// <para>When nested-family skipping is enabled, a pair is skipped when both elements resolve to
/// one top-level family instance: a parent and its nested family, and nested families of one parent,
/// overlap by family design. The relation is read from the model, so it does not depend on the
/// rule's formulas or on whether the parent itself is selected.</para>
/// <para>When connected-element and nested-family skipping are both enabled, a connected element
/// contributes its whole family tree and the insulation and lining of that tree, and the target's
/// ancestors supply their connectors. The relation stays one connector step deep: an element
/// connected to a connected element is not added.</para>
/// <para>An insulation or lining element and its host, and two such elements on one host, are skipped
/// as a pair by default: they are placed on the host and touch it by design.
/// <see cref="IgnoreInsulationHostCollisions"/> keeps the behaviour switchable for a future rule field.</para>
/// </remarks>
internal sealed class ElementDiagnostic(
    ElementFilterFactory elementFilterFactory,
    ElementFunctionFactory elementFunctionFactory,
    IGetElementBoundingBoxService getElementBoundingBox,
    IGetElementGeometryService getElementGeometry,
    IGetConnectedElementIdsService getConnectedElementIds,
    IDocumentQueryService documentQueries,
    ILogger<ElementDiagnostic> logger) : IElementDiagnostic
{
    public required ElementDiagnosticId Identity { get; init; }
    public required string TakeFormula { get; init; }
    public required string GroupByFormula { get; init; }
    public bool IncludeLinks { get; init; }
    /// <summary>
    /// Gets whether elements joined to the target by MEP connectors, and the insulation and lining
    /// placed on those elements, are skipped.
    /// </summary>
    /// <remarks>
    /// When <see cref="IgnoreNestedFamilies"/> is also true, a connected element contributes its whole
    /// family tree and the insulation and lining of that tree. The relation stays one connector step
    /// deep: an element connected to a connected element is still checked.
    /// </remarks>
    public bool IgnoreConnectedElements { get; init; } = false;
    /// <summary>
    /// Gets whether a pair of an insulation or lining element with its host, or with another
    /// insulation or lining element on the same host, is skipped.
    /// </summary>
    /// <remarks>
    /// The pair is skipped regardless of <see cref="IgnoreConnectedElements"/>: insulation and lining
    /// are placed on the host and touch it by design. The property is the seam for a future rule field;
    /// no configuration value sets it yet.
    /// </remarks>
    public bool IgnoreInsulationHostCollisions { get; init; } = true;
    /// <summary>Gets whether elements that belong to one placed family are skipped.</summary>
    /// <remarks>
    /// When <see cref="IgnoreConnectedElements"/> is also true, the family tree of a connected element
    /// is skipped against the target, and the insulation and lining of that tree are skipped too.
    /// </remarks>
    public bool IgnoreNestedFamilies { get; init; } = false;
    /// <summary>Gets the replaceable volume calculation of the solid check, used by tests only.</summary>
    /// <remarks>
    /// Revit rejects the intersection of touching geometry only for some real models, so a test cannot
    /// obtain that rejection deterministically; <see langword="null"/> from the calculation stands for
    /// a rejected operation and lets the test simulate it.
    /// </remarks>
    internal Func<Solid, Solid, double?>? IntersectionVolume { get; init; }

    // Reused between target checks on the Revit API thread; FindIntersections finishes consuming it
    // before the next query.
    private readonly List<Element> _spatialCandidates = [];

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        IReadOnlyCollection<Solid> targetSolids = getElementGeometry.Execute(targetElement, view);

        if (targetSolids.Count == 0) return DiagnosticFeedbacks.Valid;

        BoundingBoxXYZ targetBoundingBox = getElementBoundingBox.Execute(targetElement, view);
        ElementGroups groups = Groups.Get(document, view);
        string group = Groups.GroupOf(groups, targetElement);
        BoundingBoxGridIndex spatialIndex = GetSpatialIndex(document, view, groups, group);
        // With both flags enabled, a connected element contributes its family tree and that tree's
        // insulation and lining, and the target's ancestors supply their connectors. The relation
        // stays one connector step deep: an element connected to a connected element is not added.
        HashSet<long>? connectedIds = IgnoreConnectedElements
            ? getConnectedElementIds.Execute(targetElement, IgnoreNestedFamilies)
            : null;
        FamilyTrees? familyTrees = IgnoreNestedFamilies
            ? documentQueries.GetCached(
                document, null, CollisionQuery.FamilyTreeRoots, static () => new FamilyTrees())
            : null;
        PairIntersectionCache pairCache = Intersections.GetCache(document, view);
        Collisions collisions = FindIntersections(
            view, spatialIndex, targetElement, targetBoundingBox, targetSolids, connectedIds,
            familyTrees, pairCache);
        LinkCollisions links = IncludeLinks
            ? Links.Find(document, view, targetElement, targetBoundingBox, targetSolids, group)
            : LinkCollisions.Empty;

        // A verified collision wins: the finding is a real overlap even when other pairs of the same
        // target could not be compared, and those pairs stay visible in the log only.
        if (collisions.Hits is { Count: > 0 } || links.Hits.Count > 0)
            return DiagnosticFeedbacks.Of(CreateCollisionFeedback(collisions.Hits ?? [], links.Hits));

        if (collisions.Unverified is not { Count: > 0 } && links.Unverified.Count == 0)
            return DiagnosticFeedbacks.Valid;

        return DiagnosticFeedbacks.Of(CreateUnverifiedFeedback(collisions.Unverified ?? [], links.Unverified));
    }

    private CollisionElementPool ElementPool => field ??= new(
        elementFilterFactory, elementFunctionFactory, documentQueries, TakeFormula, GroupByFormula);

    private PairIntersections Intersections => field ??= new(documentQueries, logger, IntersectionVolume);

    private CollisionGroups Groups => field ??= new(ElementPool, getElementGeometry, documentQueries);

    private LinkedModelCollisions Links => field ??= new(
        documentQueries, getElementBoundingBox, getElementGeometry, Intersections, ElementPool, logger);

    // Built once per (document, view, formulas, group) and reused by every target element's Execute
    // call for that group - see BoundingBoxGridIndex for why this replaces a linear scan of the group
    // (O(N) bounding-box comparisons per target -> O(N^2) total for the group).
    private BoundingBoxGridIndex GetSpatialIndex(
        Document document, View? view, ElementGroups groups, string group) =>
        documentQueries.GetCached<BoundingBoxGridIndex, (ElementDiagnostic Self, IEnumerable<Element> Elements, View? View)>(
            document, view, CollisionQuery.SpatialIndex,
            (this, groups.ByGroup[group], view),
            static state => state.Self.BuildSpatialIndex(state.Elements, state.View),
            ElementPool.GroupArgument(group));

    private BoundingBoxGridIndex BuildSpatialIndex(IEnumerable<Element> elements, View? view) =>
        BoundingBoxGridIndex.Build(
            elements,
            element => getElementBoundingBox.Execute(element, view));

    // Every intersecting element is collected, not only the first one found: the finding then shows
    // the complete set of collisions of the target and does not depend on the order of candidates.
    // A candidate whose solids could not be compared is collected apart from the intersecting ones,
    // because the report must not present it as a collision.
    private Collisions FindIntersections(
        View? view,
        BoundingBoxGridIndex spatialIndex,
        Element targetElement,
        BoundingBoxXYZ targetBoundingBox,
        IReadOnlyCollection<Solid> targetSolids,
        HashSet<long>? connectedIds,
        FamilyTrees? familyTrees,
        PairIntersectionCache pairCache)
    {
        long targetElementId = targetElement.Id.IdValue();
        // Most targets have no collisions; allocate the result lists only on the first hit.
        List<Element>? intersections = null;
        List<Element>? unverified = null;
        spatialIndex.Query(targetBoundingBox, _spatialCandidates);

        for (int candidateIndex = 0; candidateIndex < _spatialCandidates.Count; candidateIndex++)
        {
            Element element = _spatialCandidates[candidateIndex];
            long elementId = element.Id.IdValue();

            if (elementId == targetElementId) continue;

            // Insulation and lining are placed on the host and touch it by design. Their pair with
            // the host, and with another such element on the same host, is skipped even when the
            // rule checks connected elements.
            if (IgnoreInsulationHostCollisions && IsInsulationHostPair(targetElement, element)) continue;

            // Joined elements overlap by family geometry at the joint; checking them wastes
            // the bounding-box, geometry and Boolean work below on a certain false positive.
            // Connector references are mutual, so the target set covers both check directions.
            if (connectedIds?.Contains(elementId) == true) continue;

            // A parent and its nested components, and nested components of one parent, belong to
            // one placed family: their overlap is decided inside the family, so the pair is
            // skipped even when the parent itself is not selected by the rule.
            if (familyTrees?.AreRelated(targetElement, element) == true) continue;

            // The index compared the world-space bounds of the pair already, so a candidate goes
            // straight to the solids. Asking the bounding-box service here again made the cached
            // lookup, with its document and element reads, the dominant cost of a run.
            // The pair cache is checked before the solids are fetched: a pair seen from the other
            // target's side must not pay the geometry cache lookup again.
            PairIntersectionKey pairKey = PairIntersectionKey.Host(elementId, targetElementId);
            if (!pairCache.TryGetValue(pairKey, out PairIntersectionResult result))
            {
                IReadOnlyCollection<Solid> solids = getElementGeometry.Execute(element, view);
                result = Intersections.Intersects(
                    pairCache,
                    pairKey,
                    solids,
                    targetSolids,
                    elementId,
                    targetElementId);
            }

            if (result == PairIntersectionResult.Intersects)
                (intersections ??= []).Add(element);
            else if (result == PairIntersectionResult.Unverified)
                (unverified ??= []).Add(element);
        }

        return new Collisions(intersections, unverified);
    }

    private static bool IsInsulationHostPair(Element first, Element second)
    {
        ElementId firstHostId = InsulationHostId(first);
        ElementId secondHostId = InsulationHostId(second);
        return firstHostId == second.Id
            || secondHostId == first.Id
            || (firstHostId == secondHostId && firstHostId != ElementId.InvalidElementId);
    }

    private static ElementId InsulationHostId(Element element) =>
        element is InsulationLiningBase insulation ? insulation.HostElementId : ElementId.InvalidElementId;

    private static DiagnosticFeedback CreateCollisionFeedback(
        List<Element> intersections, List<LinkHit> linkHits)
    {
        Sort(intersections, linkHits);

        // Linked hits stay text-only: they never enter the dependency list, so visualization and fix
        // pipelines keep working with host elements alone. Linked identifiers stay out of the clickable
        // element identifiers as well: a linked number resolved in the host document could point at
        // an unrelated host element, so only host identifiers become links.
        return new(
            DiagnosticVerdict.NotValid,
            CreateIntersectionArguments(intersections, linkHits),
            [.. intersections]);
    }

    // A pair whose solids could not be compared is reported as unverified rather than as a collision:
    // the rule's own message would claim an overlap that the check never established. The wording
    // explains the reason in user terms, and the listed elements are exactly the pairs to review.
    private static DiagnosticFeedback CreateUnverifiedFeedback(
        List<Element> unverifiedElements, List<LinkHit> unverifiedLinks)
    {
        Sort(unverifiedElements, unverifiedLinks);

        return new(
            DiagnosticVerdict.NotValid,
            CreateIntersectionArguments(unverifiedElements, unverifiedLinks),
            [.. unverifiedElements])
        {
            MessageFormat = CollisionDiagnosticLocalizations.GetString("Unverified_message"),
        };
    }

    // Ordered by identifier so the message and the dependency list are the same on every run.
    private static void Sort(List<Element> elements, List<LinkHit> linkHits)
    {
        elements.Sort((first, second) => first.Id.IdValue().CompareTo(second.Id.IdValue()));
        linkHits.Sort((first, second) =>
        {
            int byLink = string.Compare(first.LinkName, second.LinkName, StringComparison.Ordinal);
            return byLink != 0 ? byLink : first.Id.IdValue().CompareTo(second.Id.IdValue());
        });
    }

    private static Dictionary<string, object> CreateIntersectionArguments(
        List<Element> elements, List<LinkHit> linkHits) => new()
        {
            { "intersection.elementNames", elements.Select(element => element.Name).Concat(linkHits.Select(hit => $"{hit.Name} [{hit.LinkName}]")).ToArray() },
            { "intersection.elementIds", elements.Select(element => element.Id).ToArray() },
            { "intersection.count", elements.Count + linkHits.Count },
        };

    // One target's narrow-phase result: the pairs that really overlap and the pairs whose overlap
    // could not be determined. A value type avoids one object per target; the lists stay null when
    // the target has no hits of that kind.
    private readonly record struct Collisions(List<Element>? Hits, List<Element>? Unverified);
}
