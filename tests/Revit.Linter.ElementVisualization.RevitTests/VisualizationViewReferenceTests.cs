using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.ElementVisualization.Services;

namespace Revit.Linter.ElementVisualization.RevitTests;

/// <summary>
/// Covers the reference state of the shared visualization view: the template, detail level, display
/// style, section box and category visibility are reset before every show.
/// </summary>
public sealed class VisualizationViewReferenceTests : ElementVisualizationTestBase
{
    [Test]
    public async Task Apply_resets_the_view_to_the_reference_state_and_release_keeps_it()
    {
        Document document = _document!;
        View3D view = _view!;
        Category walls = document.Settings.Categories.get_Item(BuiltInCategory.OST_Walls);
        ElementId wallCategoryId = walls.Id;
        Category subcategory;
        using (var transaction = new Transaction(document, "Create a subcategory"))
        {
            transaction.Start();
            subcategory = document.Settings.Categories.NewSubcategory(walls, "Test insulation");
            transaction.Commit();
        }

        ElementId subcategoryId = subcategory.Id;
        VisualizationViewReference reference = new(NullLogger<VisualizationViewReference>.Instance);

        using (var transaction = new Transaction(document, "Set a dirty view state"))
        {
            transaction.Start();
            view.DetailLevel = ViewDetailLevel.Coarse;
            view.DisplayStyle = DisplayStyle.Wireframe;
            view.IsSectionBoxActive = true;
            view.SetCategoryHidden(wallCategoryId, true);
            view.SetCategoryHidden(subcategoryId, true);
            transaction.Commit();
        }

        bool enabled = reference.Apply(document, view);

        await Assert.That(enabled).IsTrue();
        await Assert.That(view.IsTemporaryViewPropertiesModeEnabled()).IsTrue();
        await Assert.That(view.DetailLevel).IsEqualTo(ViewDetailLevel.Fine);
        await Assert.That(view.DisplayStyle).IsEqualTo(DisplayStyle.Shading);
        await Assert.That(view.IsSectionBoxActive).IsFalse();
        await Assert.That(view.GetCategoryHidden(wallCategoryId)).IsFalse();
        await Assert.That(view.GetCategoryHidden(subcategoryId)).IsFalse();

        using (var transaction = new Transaction(document, "Change the view during the show"))
        {
            transaction.Start();
            view.DetailLevel = ViewDetailLevel.Coarse;
            view.DisplayStyle = DisplayStyle.Wireframe;
            view.IsSectionBoxActive = true;
            view.SetCategoryHidden(wallCategoryId, true);
            view.SetCategoryHidden(subcategoryId, true);
            transaction.Commit();
        }

        reference.Release(document, view);

        await Assert.That(view.IsTemporaryViewPropertiesModeEnabled()).IsFalse();
        await Assert.That(view.DetailLevel).IsEqualTo(ViewDetailLevel.Fine);
        await Assert.That(view.DisplayStyle).IsEqualTo(DisplayStyle.Shading);
        await Assert.That(view.IsSectionBoxActive).IsFalse();
        await Assert.That(view.GetCategoryHidden(wallCategoryId)).IsFalse();
        await Assert.That(view.GetCategoryHidden(subcategoryId)).IsFalse();
    }
}
