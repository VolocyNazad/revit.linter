using Autodesk.Revit.DB.Mechanical;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementAccentor.DI;
using Revit.Linter.ElementHeatmap.DI;
using Revit.Linter.ElementVisualization.DI;

namespace Revit.Linter.ElementHeatmap.RevitTests;

/// <summary>
/// Covers the background and the colour filters of the findings heat map: category overrides paint the
/// model, MEP elements and their subcategories join the background, one filter per colour group paints
/// the findings, and everything is restored.
/// </summary>
public sealed class ElementHeatmapServiceTests : ElementVisualizationTestBase
{
    private DirectShape? _backgroundShape;
    private Wall? _secondFindingWall;

    [Test]
    public async Task Heatmap_colours_findings_and_applies_the_transparent_background()
    {
        using ServiceProvider services = CreateServices();
        IElementHeatmapService service = services.GetRequiredService<IElementHeatmapService>();
        Document document = _document!;
        View3D view = _view!;
        ElementId wallCategoryId = document.Settings.Categories.get_Item(BuiltInCategory.OST_Walls).Id;
        ElementId backgroundCategoryId = document.Settings.Categories
            .get_Item(BuiltInCategory.OST_GenericModel).Id;
        using OverrideGraphicSettings beforeWallCategory = view.GetCategoryOverrides(wallCategoryId);
        using OverrideGraphicSettings beforeBackgroundCategory =
            view.GetCategoryOverrides(backgroundCategoryId);

        using IElementHeatmapSession session = service.Apply(
            document,
            view,
            [new FindingHeatmapEntry(_wall!.Id, DiagnosticSeverity.Error, 1)]);

        ICollection<ElementId> filters = view.GetFilters();
        await Assert.That(filters.Count).IsEqualTo(1);

        SelectionFilterElement filter = (SelectionFilterElement)document.GetElement(filters.First())!;
        ICollection<ElementId> coloredIds = filter.GetElementIds();
        await Assert.That(coloredIds.Contains(_wall.Id)).IsTrue();
        await Assert.That(coloredIds.Contains(_backgroundShape!.Id)).IsFalse();

        // A zero surface transparency means "no override" to Revit, so the finding uses one.
        using OverrideGraphicSettings color = view.GetFilterOverrides(filter.Id);
        await Assert.That(color.Transparency).IsEqualTo(1);

        // The finding keeps its own opacity through the filter, so its category can still become the
        // faint background.
        using OverrideGraphicSettings wallCategory = view.GetCategoryOverrides(wallCategoryId);
        await Assert.That(wallCategory.Transparency).IsEqualTo(99);
        using OverrideGraphicSettings backgroundCategory =
            view.GetCategoryOverrides(backgroundCategoryId);
        await Assert.That(backgroundCategory.Transparency).IsEqualTo(99);
        await Assert.That(session.ColoredElementCount).IsEqualTo(1);

        session.Restore();

        await Assert.That(view.GetFilters().Count).IsEqualTo(0);
        using OverrideGraphicSettings restoredWallCategory = view.GetCategoryOverrides(wallCategoryId);
        await Assert.That(restoredWallCategory.Transparency)
            .IsEqualTo(beforeWallCategory.Transparency);
        using OverrideGraphicSettings restoredBackgroundCategory =
            view.GetCategoryOverrides(backgroundCategoryId);
        await Assert.That(restoredBackgroundCategory.Transparency)
            .IsEqualTo(beforeBackgroundCategory.Transparency);
    }

    [Test]
    public async Task Heatmap_hides_mep_subcategories_and_filters_mep_elements()
    {
        using ServiceProvider services = CreateServices();
        IElementHeatmapService service = services.GetRequiredService<IElementHeatmapService>();
        Document document = _document!;
        View3D view = _view!;
        Duct duct;
        using (Transaction transaction = new(document, "Create a duct"))
        {
            transaction.Start();
            duct = CreateDuct(document, _wall!.LevelId);
            transaction.Commit();
        }

        ElementId centerlineCategoryId = document.Settings.Categories
            .get_Item(BuiltInCategory.OST_DuctCurvesCenterLine).Id;
        await Assert.That(view.GetCategoryHidden(centerlineCategoryId)).IsFalse();

        using IElementHeatmapSession session = service.Apply(
            document,
            view,
            [new FindingHeatmapEntry(_wall.Id, DiagnosticSeverity.Error, 1)]);

        // The center lines of a duct are a subcategory: they keep their own line style and need
        // hiding, while the duct itself joins the background filter.
        await Assert.That(view.GetCategoryHidden(centerlineCategoryId)).IsTrue();
        List<HashSet<ElementId>> filters =
        [
            .. view.GetFilters().Select(filterId =>
                ((SelectionFilterElement)document.GetElement(filterId)!)
                .GetElementIds()
                .ToHashSet())
        ];
        await Assert.That(filters.Count).IsEqualTo(2);
        await Assert.That(filters.Any(set => set.Contains(duct.Id))).IsTrue();
        await Assert.That(filters.Any(set => set.Contains(_wall.Id))).IsTrue();
        await Assert.That(session.ColoredElementCount).IsEqualTo(1);

        session.Restore();

        await Assert.That(view.GetCategoryHidden(centerlineCategoryId)).IsFalse();
        await Assert.That(view.GetFilters().Count).IsEqualTo(0);
    }

    [Test]
    public async Task Heatmap_uses_one_filter_per_colour_group()
    {
        using ServiceProvider services = CreateServices();
        IElementHeatmapService service = services.GetRequiredService<IElementHeatmapService>();
        Document document = _document!;
        View3D view = _view!;

        using IElementHeatmapSession session = service.Apply(
            document,
            view,
            [
                new FindingHeatmapEntry(_wall!.Id, DiagnosticSeverity.Error, 1),
                new FindingHeatmapEntry(_secondFindingWall!.Id, DiagnosticSeverity.Warning, 1)
            ]);

        ICollection<ElementId> filters = view.GetFilters();
        await Assert.That(filters.Count).IsEqualTo(2);

        List<HashSet<ElementId>> groups =
        [
            .. filters.Select(filterId =>
                ((SelectionFilterElement)document.GetElement(filterId)!)
                .GetElementIds()
                .ToHashSet())
        ];
        await Assert.That(groups.Any(set => set.Contains(_wall.Id))).IsTrue();
        await Assert.That(groups.Any(set => set.Contains(_secondFindingWall.Id))).IsTrue();
        await Assert.That(session.ColoredElementCount).IsEqualTo(2);

        session.Restore();

        await Assert.That(view.GetFilters().Count).IsEqualTo(0);
    }

    [Test]
    public async Task Heatmap_without_findings_changes_nothing()
    {
        using ServiceProvider services = CreateServices();
        IElementHeatmapService service = services.GetRequiredService<IElementHeatmapService>();
        Document document = _document!;
        View3D view = _view!;

        using IElementHeatmapSession session = service.Apply(document, view, []);

        await Assert.That(session.ColoredElementCount).IsEqualTo(0);
        await Assert.That(view.GetFilters().Count).IsEqualTo(0);

        ElementId wallCategoryId = document.Settings.Categories.get_Item(BuiltInCategory.OST_Walls).Id;
        using OverrideGraphicSettings category = view.GetCategoryOverrides(wallCategoryId);
        await Assert.That(category.Transparency).IsEqualTo(0);
    }

    [Test]
    public async Task Heatmap_restores_a_previous_category_override()
    {
        using ServiceProvider services = CreateServices();
        IElementHeatmapService service = services.GetRequiredService<IElementHeatmapService>();
        Document document = _document!;
        View3D view = _view!;
        ElementId backgroundCategoryId = document.Settings.Categories
            .get_Item(BuiltInCategory.OST_GenericModel).Id;

        using (Transaction transaction = new(document, "Set a previous category override"))
        {
            transaction.Start();
            using OverrideGraphicSettings previous = new();
            previous.SetSurfaceTransparency(50);
            view.SetCategoryOverrides(backgroundCategoryId, previous);
            transaction.Commit();
        }

        using IElementHeatmapSession session = service.Apply(
            document,
            view,
            [new FindingHeatmapEntry(_wall!.Id, DiagnosticSeverity.Error, 1)]);

        using (OverrideGraphicSettings applied = view.GetCategoryOverrides(backgroundCategoryId))
            await Assert.That(applied.Transparency).IsEqualTo(99);

        session.Restore();

        using OverrideGraphicSettings restored = view.GetCategoryOverrides(backgroundCategoryId);
        await Assert.That(restored.Transparency).IsEqualTo(50);
    }

    [Test]
    public async Task Heatmap_skips_a_finding_whose_target_is_a_type()
    {
        using ServiceProvider services = CreateServices();
        IElementHeatmapService service = services.GetRequiredService<IElementHeatmapService>();
        Document document = _document!;
        View3D view = _view!;

        using IElementHeatmapSession session = service.Apply(
            document,
            view,
            [new FindingHeatmapEntry(_wall!.GetTypeId(), DiagnosticSeverity.Error, 1)]);

        await Assert.That(session.ColoredElementCount).IsEqualTo(0);
        await Assert.That(session.SkippedElementCount).IsEqualTo(1);
        await Assert.That(view.GetFilters().Count).IsEqualTo(0);
    }

    private protected override void CreateAdditionalElements()
    {
        Level level = new FilteredElementCollector(_document!)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .First();
        // The background element belongs to another model category, so the test checks the background
        // of a category without findings as well as the category of a finding.
        _backgroundShape = CreateBackgroundShape(_document!);
        _secondFindingWall = Wall.Create(
            _document!,
            Line.CreateBound(new XYZ(0, 10, 0), new XYZ(10, 10, 0)),
            level.Id,
            false);
    }

    private static Duct CreateDuct(Document document, ElementId levelId)
    {
        MechanicalSystemType systemType = new FilteredElementCollector(document)
            .OfClass(typeof(MechanicalSystemType)).Cast<MechanicalSystemType>().First();
        DuctType ductType = new FilteredElementCollector(document)
            .OfClass(typeof(DuctType)).Cast<DuctType>().First();
        return Duct.Create(
            document,
            systemType.Id,
            ductType.Id,
            levelId,
            new XYZ(0, 25, 10),
            new XYZ(10, 25, 10));
    }

    private static DirectShape CreateBackgroundShape(Document document)
    {
        CurveLoop profile = new();
        profile.Append(Line.CreateBound(new XYZ(0, 18, 0), new XYZ(5, 18, 0)));
        profile.Append(Line.CreateBound(new XYZ(5, 18, 0), new XYZ(5, 23, 0)));
        profile.Append(Line.CreateBound(new XYZ(5, 23, 0), new XYZ(0, 23, 0)));
        profile.Append(Line.CreateBound(new XYZ(0, 23, 0), new XYZ(0, 18, 0)));
        Solid solid = GeometryCreationUtilities.CreateExtrusionGeometry([profile], XYZ.BasisZ, 1);
        DirectShape shape = DirectShape.CreateElement(
            document, new ElementId(BuiltInCategory.OST_GenericModel));
        shape.SetShape([solid]);
        shape.SetName("Heatmap background");
        return shape;
    }

    private static ServiceProvider CreateServices()
    {
        ServiceCollection services = new();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddElementAccentor();
        services.AddElementVisualization();
        services.AddElementHeatmap();
        return services.BuildServiceProvider();
    }
}
