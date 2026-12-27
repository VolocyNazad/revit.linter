using Revit.Sugar;

namespace Revit.Linter.CollisionDiagnostics.Infrastructure;

/// <summary>Answers whether two elements belong to one placed family and caches family tree identifiers.</summary>
/// <remarks>
/// Nested family instances form a tree through <c>FamilyInstance.SuperComponent</c>: a parent, its
/// nested components and everything below them all resolve to one top-level instance. Roots are
/// cached per element because a run meets the same elements as candidates for many targets. The
/// identifiers of a whole tree are cached per root, so connected-element collection does not walk
/// <c>GetSubComponentIds()</c> and <c>Document.GetElement</c> again for every connected element of
/// the same family. A linked document is never walked: nesting cannot cross a Revit link.
/// </remarks>
internal sealed class FamilyTrees
{
    private readonly Dictionary<long, long> _rootIdByElementId = [];
    private readonly Dictionary<long, long[]> _elementIdsByRootId = [];

    /// <summary>Gets whether both elements resolve to the same top-level family instance.</summary>
    internal bool AreRelated(Element first, Element second) => RootIdOf(first) == RootIdOf(second);

    /// <summary>Gets the identifiers of the element and every nested descendant of its family tree.</summary>
    /// <param name="element">The element whose family tree is read.</param>
    /// <returns>The family tree identifiers, including <paramref name="element"/>, in tree order.</returns>
    /// <remarks>
    /// The result is cached per top-level family root. Reusing the returned list avoids repeated
    /// Revit API calls for nested family instances during connected-element collection.
    /// </remarks>
    internal IReadOnlyList<long> TreeElementIds(Element element)
    {
        long elementId = element.Id.IdValue();
        if (_rootIdByElementId.TryGetValue(elementId, out long knownRootId)
            && _elementIdsByRootId.TryGetValue(knownRootId, out long[]? knownIds))
            return knownIds;

        Element root = FindRoot(element);
        long rootId = root.Id.IdValue();
        _rootIdByElementId[elementId] = rootId;
        if (_elementIdsByRootId.TryGetValue(rootId, out long[]? ids))
            return ids;

        List<long> list = [];
        CollectTreeIds(root, list);
        ids = [.. list];
        foreach (long id in ids)
            _rootIdByElementId[id] = rootId;
        _elementIdsByRootId[rootId] = ids;
        return ids;
    }

    private long RootIdOf(Element element)
    {
        long elementId = element.Id.IdValue();
        if (_rootIdByElementId.TryGetValue(elementId, out long knownRootId)) return knownRootId;

        long rootId = FindRoot(element).Id.IdValue();
        _rootIdByElementId[elementId] = rootId;
        return rootId;
    }

    private static Element FindRoot(Element element)
    {
        Element root = element;
        while (root is FamilyInstance instance && instance.SuperComponent is { } parent)
            root = parent;
        return root;
    }

    private static void CollectTreeIds(Element element, List<long> ids)
    {
        ids.Add(element.Id.IdValue());
        if (element is not FamilyInstance instance) return;

        foreach (ElementId childId in instance.GetSubComponentIds())
        {
            if (instance.Document.GetElement(childId) is { } child)
                CollectTreeIds(child, ids);
        }
    }
}
