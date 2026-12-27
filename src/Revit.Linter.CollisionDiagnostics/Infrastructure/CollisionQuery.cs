namespace Revit.Linter.CollisionDiagnostics.Infrastructure;

/// <summary>Names the document queries the collision module caches.</summary>
/// <remarks>
/// The cache key carries the name as a string, while the closed set of queries the module issues is
/// an enumeration: a caller cannot pass an arbitrary or misspelled name, and the set is declared once.
/// </remarks>
internal enum CollisionQuery
{
    ElementBoundingBox,
    ElementSolids,
    ConnectedElementIds,
    InsulationAndLiningIdsByHost,
    TargetElements,
    ModelCategoryFilter,
    Groups,
    SpatialIndex,
    PairIntersects,
    LinkGroups,
    LinkGroupsByInstance,
    LinkSpatialIndex,
    FamilyTreeRoots,
}

internal static class CollisionQueryExtensions
{
    private const string Prefix = "collision-diagnostics:";

    /// <summary>Gets the cache name of the query, prefixed with the owning module.</summary>
    /// <param name="query">The collision query.</param>
    /// <returns>The query name stored in the document query key.</returns>
    /// <remarks>
    /// Every arm is a compile-time constant: <see cref="Prefix"/> is <see langword="const"/> and
    /// <see langword="nameof"/> is evaluated by the compiler, so the method returns an interned
    /// literal. The former <c>Prefix + query</c> boxed the enum, called <c>ToString()</c> and
    /// concatenated two strings on every lookup, allocating a new string in the collision hot path.
    /// A switch over the closed enum keeps the names explicit and allocation-free at the call site.
    /// </remarks>
    internal static string CacheName(this CollisionQuery query) => query switch
    {
        CollisionQuery.ElementBoundingBox => Prefix + nameof(CollisionQuery.ElementBoundingBox),
        CollisionQuery.ElementSolids => Prefix + nameof(CollisionQuery.ElementSolids),
        CollisionQuery.ConnectedElementIds => Prefix + nameof(CollisionQuery.ConnectedElementIds),
        CollisionQuery.InsulationAndLiningIdsByHost => Prefix + nameof(CollisionQuery.InsulationAndLiningIdsByHost),
        CollisionQuery.TargetElements => Prefix + nameof(CollisionQuery.TargetElements),
        CollisionQuery.ModelCategoryFilter => Prefix + nameof(CollisionQuery.ModelCategoryFilter),
        CollisionQuery.Groups => Prefix + nameof(CollisionQuery.Groups),
        CollisionQuery.SpatialIndex => Prefix + nameof(CollisionQuery.SpatialIndex),
        CollisionQuery.PairIntersects => Prefix + nameof(CollisionQuery.PairIntersects),
        CollisionQuery.LinkGroups => Prefix + nameof(CollisionQuery.LinkGroups),
        CollisionQuery.LinkGroupsByInstance => Prefix + nameof(CollisionQuery.LinkGroupsByInstance),
        CollisionQuery.LinkSpatialIndex => Prefix + nameof(CollisionQuery.LinkSpatialIndex),
        CollisionQuery.FamilyTreeRoots => Prefix + nameof(CollisionQuery.FamilyTreeRoots),
        _ => throw new ArgumentOutOfRangeException(nameof(query), query, null),
    };
}
