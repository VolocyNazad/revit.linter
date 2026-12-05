using Autodesk.Revit.DB;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.Testing;

/// <summary>
/// Builds the levels, walls, materials and family elements the Revit diagnostic tests use as fixtures.
/// </summary>
public static class TestModelBuilder
{
    /// <summary>Millimetres in one Revit internal foot.</summary>
    public const double MillimetersInFoot = 1.0 / 304.8;

    /// <summary>Creates a level at the given elevation.</summary>
    /// <param name="document">The document that receives the level.</param>
    /// <param name="elevationMillimeters">The elevation in millimetres; zero by default.</param>
    /// <returns>The created level.</returns>
    public static Level CreateLevel(Document document, double elevationMillimeters = 0)
    {
        using Transaction transaction = new(document, "Create test level");
        transaction.Start();
        Level level = Level.Create(document, elevationMillimeters * MillimetersInFoot);
        transaction.Commit();
        return level;
    }

    /// <summary>Creates a wall along the X axis on a level.</summary>
    /// <param name="document">The document that receives the wall.</param>
    /// <param name="baseMillimeters">The base elevation in millimetres.</param>
    /// <param name="heightMillimeters">The unconnected height in millimetres.</param>
    /// <param name="level">The level to host the wall; created from the base elevation when omitted.</param>
    /// <returns>The created wall.</returns>
    public static Wall CreateWall(
        Document document, double baseMillimeters, double heightMillimeters, Level? level = null)
    {
        level ??= CreateLevel(document, baseMillimeters);
        using Transaction transaction = new(document, "Create test wall");
        transaction.Start();
        Wall wall = Wall.Create(
            document,
            Line.CreateBound(
                new XYZ(0, 0, baseMillimeters * MillimetersInFoot),
                new XYZ(10, 0, baseMillimeters * MillimetersInFoot)),
            level.Id,
            false);
        wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM).Set(heightMillimeters * MillimetersInFoot);
        transaction.Commit();
        return wall;
    }

    /// <summary>Gives the wall type a single layer of the material.</summary>
    /// <param name="document">The document that owns the wall.</param>
    /// <param name="wall">The wall whose type receives the material.</param>
    /// <param name="materialId">The material to assign.</param>
    public static void AssignSingleLayerMaterial(Document document, Wall wall, ElementId materialId)
    {
        using Transaction transaction = new(document, "Assign test wall material");
        transaction.Start();
        WallType wallType = (WallType)document.GetElement(wall.GetTypeId());
        CompoundStructure structure = CompoundStructure.CreateSingleLayerCompoundStructure(
            MaterialFunctionAssignment.Structure, 200 * MillimetersInFoot, materialId);
        wallType.SetCompoundStructure(structure);
        transaction.Commit();
    }

    /// <summary>Creates a group of two direct shapes.</summary>
    /// <param name="document">The document that receives the group.</param>
    /// <returns>The created group.</returns>
    public static Group CreateGroup(Document document)
    {
        using (Transaction transaction = new(document, "Create test group"))
        {
            transaction.Start();
            ElementId categoryId = Category.GetCategory(document, BuiltInCategory.OST_GenericModel).Id;
            DirectShape first = DirectShape.CreateElement(document, categoryId);
            DirectShape second = DirectShape.CreateElement(document, categoryId);
            // Newly created members must be regenerated before grouping: otherwise
            // the grouping is rolled back and the returned reference is not valid.
            // The group is collected afresh after the commit instead of trusting it.
            document.Regenerate();
            document.Create.NewGroup([first.Id, second.Id]);
            transaction.Commit();
        }
        return new FilteredElementCollector(document)
            .OfClass(typeof(Group))
            .Cast<Group>()
            .Single();
    }

    /// <summary>Creates a group that contains the inner group and one direct shape.</summary>
    /// <param name="document">The document that receives the group.</param>
    /// <param name="innerGroup">The group that becomes the nested member.</param>
    /// <returns>The created outer group.</returns>
    public static Group CreateOuterGroup(Document document, Group innerGroup)
    {
        using Transaction transaction = new(document, "Create test outer group");
        transaction.Start();
        ElementId categoryId = Category.GetCategory(document, BuiltInCategory.OST_GenericModel).Id;
        DirectShape shape = DirectShape.CreateElement(document, categoryId);
        document.Regenerate();
        document.Create.NewGroup([shape.Id, innerGroup.Id]);
        transaction.Commit();
        return new FilteredElementCollector(document)
            .OfClass(typeof(Group))
            .Cast<Group>()
            .First(group => group.Id != innerGroup.Id);
    }

    /// <summary>Creates a direct shape box with a solid the collision checks can measure.</summary>
    /// <param name="document">The document that receives the shape.</param>
    /// <param name="minX">The left edge of the footprint in feet.</param>
    /// <param name="minY">The bottom edge of the footprint in feet.</param>
    /// <param name="sizeX">The footprint length in feet.</param>
    /// <param name="sizeY">The footprint width in feet.</param>
    /// <returns>The created direct shape.</returns>
    public static DirectShape CreateBox(Document document, double minX, double minY, double sizeX, double sizeY)
    {
        XYZ corner0 = new(minX, minY, 0);
        XYZ corner1 = new(minX + sizeX, minY, 0);
        XYZ corner2 = new(minX + sizeX, minY + sizeY, 0);
        XYZ corner3 = new(minX, minY + sizeY, 0);
        List<Curve> edges =
        [
            Line.CreateBound(corner0, corner1),
            Line.CreateBound(corner1, corner2),
            Line.CreateBound(corner2, corner3),
            Line.CreateBound(corner3, corner0),
        ];
        Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry(
            new List<CurveLoop> { CurveLoop.Create(edges) }, XYZ.BasisZ, 2);

        DirectShape shape = DirectShape.CreateElement(
            document, new ElementId(BuiltInCategory.OST_GenericModel));
        shape.SetShape(new List<GeometryObject> { solid });
        return shape;
    }

    /// <summary>Pins the element.</summary>
    /// <param name="document">The document that owns the element.</param>
    /// <param name="element">The element to pin.</param>
    public static void Pin(Document document, Element element)
    {
        using Transaction transaction = new(document, "Pin test element");
        transaction.Start();
        element.Pinned = true;
        transaction.Commit();
    }

    /// <summary>Runs the element fix in its own transaction.</summary>
    /// <param name="document">The document that owns the element.</param>
    /// <param name="fix">The fix to apply.</param>
    /// <param name="element">The element the fix changes.</param>
    /// <returns>The result the fix returns.</returns>
    public static bool ApplyFix(Document document, IElementFix fix, Element element)
    {
        using Transaction transaction = new(document, "Apply test fix");
        transaction.Start();
        bool result = fix.Execute(element);
        transaction.Commit();
        return result;
    }

    /// <summary>Loads a symbol from an installed profile family template into the document.</summary>
    /// <param name="document">The document that receives the profile symbol.</param>
    /// <returns>The loaded profile symbol.</returns>
    public static FamilySymbol LoadProfileSymbol(Document document)
    {
        Autodesk.Revit.ApplicationServices.Application application = document.Application
            ?? throw new InvalidOperationException("The test document has no application.");
        string templatePath = Directory
            .EnumerateFiles(application.FamilyTemplatePath, "*.rft", SearchOption.AllDirectories)
            .FirstOrDefault(path =>
                Path.GetFileNameWithoutExtension(path).Contains("profil", StringComparison.OrdinalIgnoreCase)
                || Path.GetFileNameWithoutExtension(path).Contains("профил", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"No profile family template was found below '{application.FamilyTemplatePath}'.");
        Document familyDocument = application.NewFamilyDocument(templatePath);
        try
        {
            using (Transaction transaction = new(familyDocument, "Create test profile type"))
            {
                transaction.Start();
                familyDocument.FamilyManager.NewType("LinterProfile");
                transaction.Commit();
            }
            Family family = familyDocument.LoadFamily(document);
            return new FilteredElementCollector(document)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>()
                .First(candidate => candidate.Family.Id == family.Id);
        }
        finally
        {
            familyDocument.Close(false);
        }
    }
}
