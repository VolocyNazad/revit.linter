using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Mechanical;
using Revit.Linter.DocumentQueries;
using Revit.Sugar;

namespace Revit.Linter.ElementDependencyDefiners.Infrastructure;

internal static class ElementDependencyExtensions
{
    private static readonly ElementFilter RoomFilter = new RoomFilter();
    private static readonly ElementFilter SpaceFilter = new SpaceFilter();
    private static readonly ElementFilter ScopeBoxFilter =
        new ElementCategoryFilter(BuiltInCategory.OST_VolumeOfInterest);
    private static readonly ElementFilter ElementIsNotElementTypeFilter =
        new ElementIsElementTypeFilter(inverted: true);
    private static readonly Options GeometryOptions = new();

    public static BuiltInCategory GetBuiltInCategory(this Category category)
    {
        long value = category.Id.Value();
        Type underlyingType = Enum.GetUnderlyingType(typeof(BuiltInCategory));
        if (underlyingType == typeof(int) && (value is < int.MinValue or > int.MaxValue))
            return BuiltInCategory.INVALID;

        BuiltInCategory categoryValue = (BuiltInCategory)value;
        return Enum.IsDefined(typeof(BuiltInCategory), categoryValue)
            ? categoryValue
            : BuiltInCategory.INVALID;
    }

    public static Element? GetElementHere(this Element element, ElementId id)
        => element.Document.GetElement(id);

    public static ElementType? FindElementType(this Element element)
    {
        ElementId typeId = element.GetTypeId();
        return typeId == ElementId.InvalidElementId
            ? null
            : element.Document.GetElement(typeId) as ElementType;
    }

    public static IEnumerable<Element> FindInstances(this ElementType elementType)
    {
        Document document = elementType.Document;
        foreach (ElementId elementId in elementType.GetDependentElements(ElementIsNotElementTypeFilter))
        {
            Element instance = document.GetElement(elementId);
            if (instance.GetTypeId() == elementType.Id)
                yield return instance;
        }
    }

    public static Group? FindGroup(this Element element)
        => element.GroupId == ElementId.InvalidElementId
            ? null
            : element.Document.GetElement(element.GroupId) as Group;

    public static IEnumerable<Element> FindMembers(this Group group, bool recursive = true)
    {
        foreach (ElementId memberId in group.GetMemberIds())
        {
            Element member = group.Document.GetElement(memberId);
            yield return member;

            if (recursive && member is Group nestedGroup)
                foreach (Element nestedMember in nestedGroup.FindMembers())
                    yield return nestedMember;
        }
    }

    public static IEnumerable<Element> FindInserted(this HostObject hostObject)
    {
        foreach (ElementId insertId in hostObject.FindInserts(false, false, false, false))
            if (hostObject.Document.GetElement(insertId) is { } insert)
                yield return insert;
    }

    public static IEnumerable<Element> FindInserted(this FamilyInstance host)
    {
        foreach (FamilyInstance instance in DocumentElementCollectorCache.Queries
                     .GetElementsOfClass<FamilyInstance>(host.Document))
            if (instance.Host?.Id == host.Id)
                yield return instance;
    }

    public static FamilyInstance? GetSuperPuperComponent(this FamilyInstance instance)
    {
        FamilyInstance? result = null;
        for (FamilyInstance? current = instance.SuperComponent as FamilyInstance;
             current is not null;
             current = current.SuperComponent as FamilyInstance)
            result = current;
        return result;
    }

    public static IEnumerable<FamilyInstance> GetSubComponents(
        this FamilyInstance instance,
        bool recursive = true)
    {
        foreach (ElementId id in instance.GetSubComponentIds())
        {
            if (instance.Document.GetElement(id) is not FamilyInstance child)
                continue;

            yield return child;
            if (recursive)
                foreach (FamilyInstance descendant in child.GetSubComponents())
                    yield return descendant;
        }
    }

    public static IEnumerable<Element> FindConnected(this Element element) =>
        MepConnections.GetConnectedElements(element);

    public static Element? FindRoom(this Element element)
    {
        if (element.Location is not LocationPoint location)
            return null;

        IReadOnlyList<Element> rooms = CollectRooms(element.Document);
        XYZ point = location.Point;
        for (int index = 0; index < rooms.Count; index++)
        {
            if (rooms[index] is Room room && room.IsPointInRoom(point))
                return room;
        }

        return null;
    }

    public static IEnumerable<Element> FindRooms(this Element element)
    {
        if (element.Location is not LocationPoint location)
            yield break;

        IReadOnlyList<Element> rooms = CollectRooms(element.Document);
        XYZ point = location.Point;
        for (int index = 0; index < rooms.Count; index++)
        {
            if (rooms[index] is Room room && room.IsPointInRoom(point))
                yield return room;
        }
    }

    public static Element? FindSpace(this Element element)
    {
        if (element.Location is not LocationPoint location)
            return null;

        IReadOnlyList<Element> spaces = CollectSpaces(element.Document);
        XYZ point = location.Point;
        for (int index = 0; index < spaces.Count; index++)
        {
            if (spaces[index] is Space space && space.IsPointInSpace(point))
                return space;
        }

        return null;
    }

    public static IEnumerable<Element> FindSpaces(this Element element)
    {
        if (element.Location is not LocationPoint location)
            yield break;

        IReadOnlyList<Element> spaces = CollectSpaces(element.Document);
        XYZ point = location.Point;
        for (int index = 0; index < spaces.Count; index++)
        {
            if (spaces[index] is Space space && space.IsPointInSpace(point))
                yield return space;
        }
    }

    public static IEnumerable<Element> FindPlaced<TElement>(this Room room)
        where TElement : Element
        => FindPlaced<TElement>(room.Document, room, space: null);

    public static IEnumerable<Element> FindPlaced<TElement>(this Space space)
        where TElement : Element
        => FindPlaced<TElement>(space.Document, room: null, space);

    private static IEnumerable<Element> FindPlaced<TElement>(
        Document document, Room? room, Space? space)
        where TElement : Element
    {
        foreach (Element element in DocumentElementCollectorCache.Queries
                     .GetElementsOfClass<TElement>(document))
        {
            if (element.Location is not LocationPoint location) continue;

            XYZ point = location.Point;
            bool isPlaced = room is not null
                ? room.IsPointInRoom(point)
                : space!.IsPointInSpace(point);
            if (isPlaced)
                yield return element;
        }
    }

    public static Element? FindScopeBox(this Element element)
    {
        IReadOnlyList<Element> scopeBoxes = CollectScopeBoxes(element.Document);
        for (int index = 0; index < scopeBoxes.Count; index++)
        {
            Element scopeBox = scopeBoxes[index];
            if (scopeBox.IsElementInScopeBox(element.Id))
                return scopeBox;
        }

        return null;
    }

    public static IEnumerable<Element> FindScopeBoxes(this Element element)
    {
        IReadOnlyList<Element> scopeBoxes = CollectScopeBoxes(element.Document);
        for (int index = 0; index < scopeBoxes.Count; index++)
        {
            Element scopeBox = scopeBoxes[index];
            if (scopeBox.IsElementInScopeBox(element.Id))
                yield return scopeBox;
        }
    }

    public static IEnumerable<Element> FindPlacedInsideScopeBox(this Element scopeBox) =>
        GetPlacedInsideScopeBox(scopeBox);

    private static IReadOnlyList<Element> GetPlacedInsideScopeBox(Element scopeBox) =>
        DocumentElementCollectorCache.GetOrCreate(
            scopeBox.Document,
            "scope-box:elements",
            scopeBox.Id,
            scopeBox,
            static currentScopeBox => BuildPlacedInsideScopeBox(currentScopeBox));

    private static Element[] BuildPlacedInsideScopeBox(Element scopeBox)
    {
        Outline? outline = GetScopeBoxOutline(scopeBox);
        if (outline is null)
            return [];

        return new FilteredElementCollector(scopeBox.Document)
            .WhereElementIsNotElementType()
            .WherePasses(new BoundingBoxIntersectsFilter(outline))
            .ToElements()
            .ToArray();
    }

    private static bool IsElementInScopeBox(this Element scopeBox, ElementId elementId)
    {
        IReadOnlyList<Element> elements = GetPlacedInsideScopeBox(scopeBox);
        for (int index = 0; index < elements.Count; index++)
        {
            if (elements[index].Id == elementId)
                return true;
        }

        return false;
    }

    private static Outline? GetScopeBoxOutline(Element scopeBox)
    {
        List<XYZ> points = [];
        foreach (GeometryObject geometryObject in scopeBox.get_Geometry(GeometryOptions))
            CollectCurvePoints(geometryObject, points);

        if (points.Count == 0)
            return null;

        double minX = double.PositiveInfinity, minY = double.PositiveInfinity, minZ = double.PositiveInfinity;
        double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity, maxZ = double.NegativeInfinity;
        foreach (XYZ point in points)
        {
            minX = Math.Min(minX, point.X);
            minY = Math.Min(minY, point.Y);
            minZ = Math.Min(minZ, point.Z);
            maxX = Math.Max(maxX, point.X);
            maxY = Math.Max(maxY, point.Y);
            maxZ = Math.Max(maxZ, point.Z);
        }

        return new Outline(
            new XYZ(minX, minY, minZ),
            new XYZ(maxX, maxY, maxZ));
    }

    private static IReadOnlyList<Element> CollectRooms(Document document) =>
        Collect(document, "rooms", document, static currentDocument =>
            new FilteredElementCollector(currentDocument).WherePasses(RoomFilter));

    private static IReadOnlyList<Element> CollectSpaces(Document document) =>
        Collect(document, "spaces", document, static currentDocument =>
            new FilteredElementCollector(currentDocument).WherePasses(SpaceFilter));

    private static IReadOnlyList<Element> CollectScopeBoxes(Document document) =>
        Collect(document, "scope-boxes", document, static currentDocument =>
            new FilteredElementCollector(currentDocument).WherePasses(ScopeBoxFilter));

    private static void CollectCurvePoints(GeometryObject geometryObject, ICollection<XYZ> points)
    {
        if (geometryObject is Curve curve)
        {
            points.Add(curve.GetEndPoint(0));
            points.Add(curve.GetEndPoint(1));
        }
        else if (geometryObject is GeometryInstance instance)
        {
            foreach (GeometryObject nestedObject in instance.GetInstanceGeometry())
                CollectCurvePoints(nestedObject, points);
        }
    }

    private static IReadOnlyList<Element> Collect<TState>(
        Document document,
        string collectorKey,
        TState state,
        Func<TState, FilteredElementCollector> collectorFactory)
        => DocumentElementCollectorCache.GetOrCreate(
            document,
            collectorKey,
            (State: state, Factory: collectorFactory),
            static pair => pair.Factory(pair.State).ToElements().ToArray());

    public static IEnumerable<Element> FindExternalInsulations(this Element element)
        => FindInsulations(element, includeExternal: true, includeInternal: false);

    public static IEnumerable<Element> FindInternalInsulations(this Element element)
        => FindInsulations(element, includeExternal: false, includeInternal: true);

    public static IEnumerable<Element> FindInsulations(this Element element)
        => FindInsulations(element, includeExternal: true, includeInternal: true);

    private static IEnumerable<Element> FindInsulations(
        Element element,
        bool includeExternal,
        bool includeInternal)
    {
        if (element is ElementType || element.Category is null)
            yield break;

        BuiltInCategory category = element.Category.GetBuiltInCategory();
        bool isDuct = InsulationUtils.DuctCategoryElementsWithInsulation.Contains(category);
        bool isPipe = InsulationUtils.PipeCategoryElementsWithInsulation.Contains(category);
        if (!isDuct && !isPipe)
            yield break;

        if (includeExternal)
            foreach (ElementId id in InsulationLiningBase.GetInsulationIds(element.Document, element.Id))
                yield return element.Document.GetElement(id);

        if (includeInternal && isDuct)
            foreach (ElementId id in InsulationLiningBase.GetLiningIds(element.Document, element.Id))
                yield return element.Document.GetElement(id);
    }
}

internal static class InsulationUtils
{
    public static readonly HashSet<BuiltInCategory> DuctCategoryElementsWithInsulation =
        new HashSet<BuiltInCategory>
        {
            BuiltInCategory.OST_DuctCurves,
            BuiltInCategory.OST_DuctFitting,
            BuiltInCategory.OST_FlexDuctCurves,
            BuiltInCategory.OST_DuctAccessory,
        };

    public static readonly HashSet<BuiltInCategory> PipeCategoryElementsWithInsulation =
        new HashSet<BuiltInCategory>
        {
            BuiltInCategory.OST_PipeCurves,
            BuiltInCategory.OST_PipeFitting,
            BuiltInCategory.OST_FlexPipeCurves,
            BuiltInCategory.OST_PipeAccessory,
        };
}
