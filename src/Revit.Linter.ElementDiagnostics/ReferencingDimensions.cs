using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics;

/// <summary>
/// Resolves the dimensions that reference an element and reports whether any of them constrains it.
/// </summary>
/// <remarks>
/// The reference line and reference plane checks share the same cached map: both must read it through
/// this type, or a change to the map type breaks the other check at run time.
/// </remarks>
internal static class ReferencingDimensions
{
    private const string QueryKey = "element-diagnostics:dimensions-by-referenced-element";

    /// <summary>Returns whether a referencing dimension is constrained.</summary>
    /// <param name="documentQueries">The query service that caches the reference map.</param>
    /// <param name="document">The document that owns the element.</param>
    /// <param name="elementId">The reference line or plane to inspect.</param>
    public static bool IsConstrained(
        IDocumentQueryService documentQueries, Document document, ElementId elementId) =>
        GetReferencingDimensions(documentQueries, document, elementId).Any(IsConstrained);

    // Multi-segment dimensions never show up in GetDependentElements, so referencing dimensions are
    // resolved through their references instead (cached once per run).
    private static IReadOnlyCollection<Dimension> GetReferencingDimensions(
        IDocumentQueryService documentQueries, Document document, ElementId elementId)
    {
        Dictionary<ElementId, HashSet<Dimension>> dimensionsByElement =
            documentQueries.GetOrCreate<Dictionary<ElementId, HashSet<Dimension>>, (IDocumentQueryService Queries, Document Document)>(
                DocumentQueryKey.Create(document, QueryKey),
                (documentQueries, document),
                static state => BuildReferenceMap(state.Queries, state.Document));
        return dimensionsByElement.TryGetValue(elementId, out HashSet<Dimension>? dimensions)
            ? dimensions
            : [];
    }

    private static Dictionary<ElementId, HashSet<Dimension>> BuildReferenceMap(
        IDocumentQueryService documentQueries, Document document)
    {
        Dictionary<ElementId, HashSet<Dimension>> dimensionsByElement = [];
        // Dimensions are shared with the other diagnostics through the class query instead of
        // a dedicated collector per map build.
        IReadOnlyList<Dimension> dimensions = documentQueries.GetElementsOfClass<Dimension>(document);
        foreach (Dimension dimension in dimensions)
        {
            foreach (Reference reference in dimension.References)
            {
                if (reference.ElementId == ElementId.InvalidElementId) continue;
                if (!dimensionsByElement.TryGetValue(reference.ElementId, out HashSet<Dimension>? set))
                    dimensionsByElement[reference.ElementId] = set = [];
                set.Add(dimension);
            }
        }
        return dimensionsByElement;
    }

    private static bool IsConstrained(Dimension dimension)
    {
        // Dimension shape getters throw InvalidOperationException when the property does not apply
        // (IsLocked on multi-segment linear dimensions, AreSegmentsEqual elsewhere): every probe
        // below is defensive, and an unreadable state counts as unconstrained.
        if (TryReadLocked(dimension)) return true;
        foreach (DimensionSegment segment in dimension.Segments)
            if (TryReadSegmentLocked(segment)) return true;
        return TryReadEqualized(dimension);
    }

    private static bool TryReadLocked(Dimension dimension)
    {
        try
        {
            return dimension.IsLocked;
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException)
        {
            return false;
        }
    }

    private static bool TryReadSegmentLocked(DimensionSegment segment)
    {
        try
        {
            return segment.IsLocked;
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException)
        {
            return false;
        }
    }

    private static bool TryReadEqualized(Dimension dimension)
    {
        if (dimension.NumberOfSegments <= 1) return false;
        try
        {
            return dimension.AreSegmentsEqual;
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException)
        {
            return false;
        }
    }
}
