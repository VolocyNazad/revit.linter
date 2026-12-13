using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.ElementAccentor.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using Revit.Linter.ElementAccentor.DI;

namespace Revit.Linter.ElementVisualization.RevitTests;

/// <summary>
/// Covers the category graphics service the findings heat map uses for its background: the style is
/// applied to every category and the previous overrides come back.
/// </summary>
public sealed class CategoryOverrideServiceTests : ElementVisualizationTestBase
{
    [Test]
    public async Task Apply_sets_and_restores_the_category_overrides()
    {
        using ServiceProvider services = CreateServices();
        ICategoryOverrideService service = services.GetRequiredService<ICategoryOverrideService>();
        Document document = _document!;
        View view = _view!;
        ElementId categoryId = document.Settings.Categories.get_Item(BuiltInCategory.OST_Walls).Id;
        ViewGraphicsStyle style = new() { Transparency = 99, Halftone = true };

        using IRestoreSession session = service.Apply(document, view, [categoryId], style);

        using (OverrideGraphicSettings applied = view.GetCategoryOverrides(categoryId))
        {
            await Assert.That(applied.Transparency).IsEqualTo(99);
            await Assert.That(applied.Halftone).IsTrue();
        }

        session.Restore();

        using OverrideGraphicSettings restored = view.GetCategoryOverrides(categoryId);
        await Assert.That(restored.Transparency).IsEqualTo(0);
        await Assert.That(restored.Halftone).IsFalse();
    }

    [Test]
    public async Task Apply_keeps_a_previous_category_override_on_restore()
    {
        using ServiceProvider services = CreateServices();
        ICategoryOverrideService service = services.GetRequiredService<ICategoryOverrideService>();
        Document document = _document!;
        View view = _view!;
        ElementId categoryId = document.Settings.Categories.get_Item(BuiltInCategory.OST_Walls).Id;

        using (Transaction transaction = new(document, "Set a previous category override"))
        {
            transaction.Start();
            using OverrideGraphicSettings previous = new();
            previous.SetSurfaceTransparency(50);
            view.SetCategoryOverrides(categoryId, previous);
            transaction.Commit();
        }

        using IRestoreSession session = service.Apply(
            document,
            view,
            [categoryId],
            new ViewGraphicsStyle { Transparency = 99 });

        using (OverrideGraphicSettings applied = view.GetCategoryOverrides(categoryId))
            await Assert.That(applied.Transparency).IsEqualTo(99);

        session.Restore();

        using OverrideGraphicSettings restored = view.GetCategoryOverrides(categoryId);
        await Assert.That(restored.Transparency).IsEqualTo(50);
    }

    [Test]
    public async Task Apply_skips_a_category_that_refuses_overrides()
    {
        using ServiceProvider services = CreateServices();
        ICategoryOverrideService service = services.GetRequiredService<ICategoryOverrideService>();
        Document document = _document!;
        View view = _view!;
        ElementId walls = document.Settings.Categories.get_Item(BuiltInCategory.OST_Walls).Id;

        // MEP Spaces is a model category that Revit does not allow to override; the map must keep going.
        Category? spaces = Category.GetCategory(document, BuiltInCategory.OST_MEPSpaces)
            ?? Category.GetCategory(document, BuiltInCategory.OST_Sections);
        await Assert.That(spaces).IsNotNull();

        using IRestoreSession session = service.Apply(
            document,
            view,
            [walls, spaces.Id],
            new ViewGraphicsStyle { Transparency = 99 });

        using (OverrideGraphicSettings applied = view.GetCategoryOverrides(walls))
            await Assert.That(applied.Transparency).IsEqualTo(99);

        session.Restore();

        using OverrideGraphicSettings restored = view.GetCategoryOverrides(walls);
        await Assert.That(restored.Transparency).IsEqualTo(0);
    }

    private static ServiceProvider CreateServices()
    {
        ServiceCollection services = new();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddElementAccentor();
        return services.BuildServiceProvider();
    }
}
