using Autodesk.Revit.DB;

namespace Revit.Linter.Diagnostic.RevitTests;

/// <summary>Builds document fixtures shared by the diagnostic Revit tests of this project.</summary>
internal static class DiagnosticTestModelBuilder
{
    public static ModelCurve CreateReferenceLine(Document document, XYZ start, XYZ end)
    {
        Plane plane = Plane.CreateByNormalAndOrigin(XYZ.BasisZ, XYZ.Zero);
        SketchPlane sketchPlane = SketchPlane.Create(document, plane);
        ModelCurve line = document.FamilyCreate.NewModelCurve(Line.CreateBound(start, end), sketchPlane);
        line.ChangeToReferenceLine();
        return line;
    }

    public static Material CreateMaterial(Document document, string name)
    {
        using Transaction transaction = new(document, "Create test material");
        transaction.Start();
        ElementId materialId = Material.Create(document, name);
        transaction.Commit();
        return (Material)document.GetElement(materialId);
    }

    public static Material CreateMaterial(
        Document document,
        string name,
        ElementId appearanceAssetId,
        bool useRenderAppearanceForShading)
    {
        using Transaction transaction = new(document, "Create test material");
        transaction.Start();
        ElementId materialId = Material.Create(document, name);
        var material = (Material)document.GetElement(materialId);
        if (appearanceAssetId != ElementId.InvalidElementId)
            material.AppearanceAssetId = appearanceAssetId;
        material.UseRenderAppearanceForShading = useRenderAppearanceForShading;
        transaction.Commit();
        return material;
    }

    public static ViewSheet CreateSheet(Document document)
    {
        using Transaction transaction = new(document, "Create test sheet");
        transaction.Start();
        ViewSheet sheet = ViewSheet.Create(document, ElementId.InvalidElementId);
        transaction.Commit();
        return sheet;
    }

    public static Grid CreateGrid(Document document)
    {
        using Transaction transaction = new(document, "Create test grid");
        transaction.Start();
        Grid grid = Grid.Create(document, Line.CreateBound(new XYZ(0, 0, 0), new XYZ(0, 10000, 0)));
        transaction.Commit();
        return grid;
    }

    public static MultiSegmentGrid CreateMultiSegmentGrid(Document document)
    {
        using Transaction transaction = new(document, "Create test multi-segment grid");
        transaction.Start();
        SketchPlane sketchPlane = SketchPlane.Create(
            document, Plane.CreateByNormalAndOrigin(XYZ.BasisZ, XYZ.Zero));
        GridType gridType = new FilteredElementCollector(document)
            .OfClass(typeof(GridType))
            .Cast<GridType>()
            .First();
        CurveLoop curveLoop = new();
        curveLoop.Append(Line.CreateBound(new XYZ(0, 0, 0), new XYZ(10000, 0, 0)));
        curveLoop.Append(Line.CreateBound(new XYZ(10000, 0, 0), new XYZ(10000, 10000, 0)));
        curveLoop.Append(Line.CreateBound(new XYZ(10000, 10000, 0), new XYZ(0, 10000, 0)));
        ElementId chainId = MultiSegmentGrid.Create(document, gridType.Id, curveLoop, sketchPlane.Id);
        transaction.Commit();
        return (MultiSegmentGrid)document.GetElement(chainId)
            ?? throw new InvalidOperationException("The created multi-segment grid was not found.");
    }
}
