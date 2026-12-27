using Microsoft.Extensions.Logging;
using Revit.Linter.CollisionDiagnostics.Infrastructure.Extensions;
using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.CollisionDiagnostics.Infrastructure;

/// <summary>The cache key of one element pair, distinguishing host and linked pairs.</summary>
/// <remarks>
/// A value key avoids building a string per pair: every target meets the same unordered pair twice
/// and a collision run can evaluate thousands of pairs, so an interpolated pair identifier and the
/// <c>params</c> array of the query helper were a significant allocation source.
/// </remarks>
internal readonly record struct PairIntersectionKey(
    bool IsLink, long InstanceId, long FirstElementId, long SecondElementId)
{
    /// <summary>Creates the canonical key of a host element pair.</summary>
    /// <param name="elementId">One element identifier.</param>
    /// <param name="targetElementId">The other element identifier.</param>
    public static PairIntersectionKey Host(long elementId, long targetElementId) =>
        elementId < targetElementId
            ? new(false, 0, elementId, targetElementId)
            : new(false, 0, targetElementId, elementId);

    /// <summary>Creates the key of a host-versus-link pair.</summary>
    /// <remarks>
    /// Element identifiers repeat across documents, so the key carries the link instance. Unlike host
    /// pairs, the order is fixed: linked elements never act as targets, so every rule builds the same
    /// key for the pair.
    /// </remarks>
    /// <param name="instanceId">The link instance identifier.</param>
    /// <param name="elementId">The linked element identifier.</param>
    /// <param name="targetElementId">The host target identifier.</param>
    public static PairIntersectionKey Link(long instanceId, long elementId, long targetElementId) =>
        new(true, instanceId, elementId, targetElementId);
}

/// <summary>Caches the exact solid intersection of element pairs for one document and view.</summary>
/// <remarks>
/// The cache lives in the transaction memory cache under one key per (document, view), so all
/// collision rules share the Boolean results and a document change or view switch drops the whole
/// table. The dictionary key is a value tuple-like struct, so looking up a pair allocates nothing.
/// </remarks>
internal sealed class PairIntersectionCache
{
    private readonly Dictionary<PairIntersectionKey, PairIntersectionResult> _results = [];

    /// <summary>Gets the cached result of a pair.</summary>
    /// <param name="key">The pair key.</param>
    /// <param name="result">The cached result when found.</param>
    /// <returns><see langword="true"/> when the pair is cached.</returns>
    internal bool TryGetValue(PairIntersectionKey key, out PairIntersectionResult result) =>
        _results.TryGetValue(key, out result);

    /// <summary>Stores the result of a pair.</summary>
    /// <param name="key">The pair key.</param>
    /// <param name="result">The computed result.</param>
    internal void Add(PairIntersectionKey key, PairIntersectionResult result) =>
        _results[key] = result;
}

/// <summary>
/// Computes and caches the exact solid intersection of an element pair.
/// </summary>
/// <remarks>
/// The diagnostic checks every element as a target, so the unordered pair is met twice: once in each
/// direction. The result depends only on the two elements' solids, not on the rule, so every collision
/// rule that meets the same pair in the same document and view reuses the cached answer. A rejected
/// Boolean operation yields <see cref="PairIntersectionResult.Unverified"/>: it is not an overlap, so
/// the pair is never reported as a collision on the rejection alone. The rejection is logged at Debug
/// with the exception and the pair outcome once at Warning. The volume calculation is replaceable only
/// so a test can simulate that rejection: Revit does not reject the geometry of touching elements on
/// every model or version.
/// </remarks>
internal sealed class PairIntersections(
    IDocumentQueryService documentQueries,
    ILogger logger,
    Func<Solid, Solid, double?>? intersectionVolume = null)
{
    private const double Epsilon = 1e-6;

    /// <summary>Gets the pair-intersection cache of a document and view.</summary>
    /// <param name="document">The document the pairs belong to.</param>
    /// <param name="view">The view the geometry was computed for, or <see langword="null"/> for default geometry.</param>
    /// <returns>The shared cache of the document and view.</returns>
    /// <remarks>
    /// Callers resolve the cache once per target and pass it to every candidate check of that target;
    /// looking it up per pair would recreate the per-pair query key that the compact value key avoids.
    /// </remarks>
    internal PairIntersectionCache GetCache(Document document, View? view) =>
        documentQueries.GetCached(
            document, view, CollisionQuery.PairIntersects,
            static () => new PairIntersectionCache());

    /// <summary>Gets whether the two solids collections intersect each other.</summary>
    /// <param name="cache">The pair cache of the document and view.</param>
    /// <param name="pairKey">The key from <see cref="PairIntersectionKey"/>.</param>
    /// <param name="solids">The candidate element's solids.</param>
    /// <param name="targetSolids">The target element's solids, already in the candidate's coordinates.</param>
    /// <param name="elementId">The candidate identifier, used only for the rejection log.</param>
    /// <param name="targetElementId">The target identifier, used only for the rejection log.</param>
    /// <returns>The check result; <see cref="PairIntersectionResult.Unverified"/> when Revit rejects the Boolean operation.</returns>
    internal PairIntersectionResult Intersects(
        PairIntersectionCache cache,
        PairIntersectionKey pairKey,
        IReadOnlyCollection<Solid> solids,
        IReadOnlyCollection<Solid> targetSolids,
        long elementId,
        long targetElementId)
    {
        if (cache.TryGetValue(pairKey, out PairIntersectionResult result))
            return result;

        result = Intersects(solids, targetSolids, elementId, targetElementId);
        cache.Add(pairKey, result);
        return result;
    }

    // Inputs are already non-degenerate: ElementGeometryExtensions.CollectSolids keeps only solids
    // with Volume greater than Epsilon, so no zero-volume guard is needed here. The result volume
    // is the intersection test itself - ExecuteBooleanOperation returns a solid, not a boolean -
    // and Epsilon additionally filters out touches and slivers.
    //
    // A rejected Boolean operation is not evidence of an overlap: Revit also rejects it for coincident
    // faces and edges, which is exactly the geometry of elements that only touch. One rejected solid
    // pair says nothing about the others either, so the remaining pairs are still checked, and the pair
    // becomes a collision only on a computed intersection volume. The rejection leaves the pair
    // unverified for the report.
    private PairIntersectionResult Intersects(
        IReadOnlyCollection<Solid> solids,
        IReadOnlyCollection<Solid> targetSolids,
        long elementId,
        long targetElementId)
    {
        // Production returns a List or an empty array; keep the indexed overload allocation-free
        // for those and materialize only a non-list collection supplied by a caller or a test.
        IReadOnlyList<Solid> solidList = solids as IReadOnlyList<Solid> ?? [.. solids];
        IReadOnlyList<Solid> targetList = targetSolids as IReadOnlyList<Solid> ?? [.. targetSolids];
        return Intersects(solidList, targetList, elementId, targetElementId);
    }

    private PairIntersectionResult Intersects(
        IReadOnlyList<Solid> solids,
        IReadOnlyList<Solid> targetSolids,
        long elementId,
        long targetElementId)
    {
        bool intersectionFailed = false;

        // Indexed loops avoid boxing an enumerator of the interface on every evaluated pair.
        for (int solidIndex = 0; solidIndex < solids.Count; solidIndex++)
        {
            Solid solid = solids[solidIndex];
            for (int targetIndex = 0; targetIndex < targetSolids.Count; targetIndex++)
            {
                double? volume = GetIntersectionVolume(targetSolids[targetIndex], solid);
                if (volume is null)
                {
                    // One rejected pair of solids does not make the other pairs uncomputable; the
                    // outcome is logged once per element pair, not once per solid pair.
                    if (intersectionFailed) continue;

                    intersectionFailed = true;
                    logger.LogWarning(
                        "The solid intersection of elements {ElementId} and {TargetElementId} could not be computed; " +
                        "the pair is reported as unverified.",
                        elementId,
                        targetElementId);
                    continue;
                }

                if (volume > Epsilon) return PairIntersectionResult.Intersects;
            }
        }
        return intersectionFailed ? PairIntersectionResult.Unverified : PairIntersectionResult.None;
    }

    // The volume calculation is replaceable only for tests: production asks Revit, while a test
    // substitutes a rejection it cannot obtain from a real model deterministically. A rejected
    // operation returns null, because the exception type Revit throws has no public constructor and
    // carries no detail beyond a generic message.
    private double? GetIntersectionVolume(Solid targetSolid, Solid solid)
    {
        if (intersectionVolume is not null) return intersectionVolume(targetSolid, solid);

        try
        {
            return BooleanOperationsUtils.ExecuteBooleanOperation(
                targetSolid, solid, BooleanOperationsType.Intersect).Volume;
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException exception)
        {
            logger.LogDebug(exception, "The Boolean intersection of two solids failed");
            return null;
        }
    }
}
