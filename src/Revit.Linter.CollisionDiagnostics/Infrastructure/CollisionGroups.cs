using Revit.Linter.CollisionDiagnostics.Abstractions.Infrastructure.Services;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Extensions;
using Revit.Sugar;
using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.CollisionDiagnostics.Infrastructure;

/// <summary>
/// Partitions the elements selected by a collision rule by its <c>GroupBy</c> formula.
/// </summary>
/// <remarks>
/// The partition is cached once per (document, view, formulas): every target element of the run reads
/// the same groups. Elements without solids cannot intersect anything, so they stay out of every group
/// instead of being returned as candidates, checked and cached as non-colliding pairs for every target.
/// </remarks>
internal sealed class CollisionGroups(
    CollisionElementPool elementPool,
    IGetElementGeometryService getElementGeometry,
    IDocumentQueryService documentQueries)
{
    /// <summary>Gets the element groups of the rule, creating them on a cache miss.</summary>
    /// <param name="document">The queried document.</param>
    /// <param name="view">The view the selection is limited to, or <see langword="null"/> for the whole document.</param>
    /// <returns>The cached groups.</returns>
    internal ElementGroups Get(Document document, View? view) =>
        documentQueries.GetCached<ElementGroups, (CollisionGroups Self, CollisionElementPool Pool, Document Document, View? View)>(
            document, view, CollisionQuery.Groups,
            (this, elementPool, document, view),
            static state => state.Self.Build(state.Pool.Collect(state.Document, state.View), state.View),
            elementPool.FormulaArgument);

    /// <summary>Gets the group of one target element.</summary>
    /// <param name="groups">The groups of the current run.</param>
    /// <param name="element">The target element.</param>
    /// <returns>The target group name.</returns>
    /// <remarks>
    /// An element that was already collected resolves through the partition. Any other target — for
    /// example one filtered out of the collected pool because it has no geometry — is grouped by
    /// evaluating the grouping formula once.
    /// </remarks>
    internal string GroupOf(ElementGroups groups, Element element) =>
        groups.GroupByElementId.TryGetValue(element.Id.IdValue(), out string? knownGroup)
            ? knownGroup
            : elementPool.GroupOf(element);

    private ElementGroups Build(IList<Element> elements, View? view)
    {
        // Solids are cached, so the target and candidate checks reuse the same arrays. Elements
        // whose geometry yields no solids cannot collide; keeping them in the groups makes every
        // target pay a pair-cache lookup and a geometry lookup for each of them.
        List<Element> testable = new(elements.Count);
        for (int index = 0; index < elements.Count; index++)
        {
            Element element = elements[index];
            if (getElementGeometry.Execute(element, view).Count > 0)
                testable.Add(element);
        }

        Dictionary<long, string> groupByElementId = new(testable.Count);
        ILookup<string, Element> byGroup = testable.ToLookup(element =>
        {
            string group = elementPool.GroupOf(element);
            groupByElementId[element.Id.IdValue()] = group;
            return group;
        });
        return new ElementGroups(byGroup, groupByElementId);
    }
}

/// <summary>
/// The collected elements partitioned by the <c>GroupBy</c> formula, indexed both ways:
/// <c>ByGroup</c> answers "which elements are in this group" (keyed by group name),
/// <c>GroupByElementId</c> answers "which group does this element belong to" (keyed by element
/// identifier). Both are built in one pass so they cannot diverge.
/// </summary>
internal sealed record ElementGroups(
    ILookup<string, Element> ByGroup, Dictionary<long, string> GroupByElementId);
