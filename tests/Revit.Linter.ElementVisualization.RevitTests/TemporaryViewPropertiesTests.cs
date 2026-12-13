namespace Revit.Linter.ElementVisualization.RevitTests;

/// <summary>
/// Probes whether Revit's Temporary View Properties mode can hold the reference state of the
/// visualization view and discard every change a visualization makes to it.
/// </summary>
public sealed class TemporaryViewPropertiesTests : ElementVisualizationTestBase
{
    [Test]
    public async Task Temporary_view_properties_discards_visualization_changes()
    {
        Document document = _document!;
        View3D view = _view!;
        Wall wall = _wall!;

        using (var transaction = new Transaction(document, "Set the reference view state"))
        {
            transaction.Start();
            view.ViewTemplateId = ElementId.InvalidElementId;
            view.DetailLevel = ViewDetailLevel.Fine;
            view.DisplayStyle = DisplayStyle.Shading;
            view.IsSectionBoxActive = false;
            transaction.Commit();
        }

        await Assert.That(view.CanEnableTemporaryViewPropertiesMode()).IsTrue();

        using (var transaction = new Transaction(document, "Enable temporary view properties"))
        {
            transaction.Start();
            bool enabled = view.EnableTemporaryViewPropertiesMode(view.Id);
            transaction.Commit();
            await Assert.That(enabled).IsTrue();
        }

        await Assert.That(view.IsTemporaryViewPropertiesModeEnabled()).IsTrue();

        SelectionFilterElement filter;
        using (var transaction = new Transaction(document, "Apply visualization changes"))
        {
            transaction.Start();
            view.DetailLevel = ViewDetailLevel.Coarse;
            view.DisplayStyle = DisplayStyle.Wireframe;
            view.IsSectionBoxActive = true;
            using OverrideGraphicSettings overrides = new();
            overrides.SetProjectionLineColor(new Color(255, 0, 0));
            view.SetElementOverrides(wall.Id, overrides);
            view.IsolateElementsTemporary([wall.Id]);
            view.SetCategoryHidden(wall.Category.Id, true);
            filter = SelectionFilterElement.Create(document, "Temporary view properties probe");
            filter.SetElementIds([wall.Id]);
            view.AddFilter(filter.Id);
            transaction.Commit();
        }

        using (var transaction = new Transaction(document, "Disable temporary view properties"))
        {
            transaction.Start();
            view.EnableTemporaryViewPropertiesMode(ElementId.InvalidElementId);
            transaction.Commit();
        }

        await Assert.That(view.IsTemporaryViewPropertiesModeEnabled()).IsFalse();
        string state = string.Join(
            ";",
            $"d={view.DetailLevel}",
            $"s={view.DisplayStyle}",
            $"b={view.IsSectionBoxActive}",
            $"i={view.IsTemporaryHideIsolateActive()}",
            $"c={view.GetCategoryHidden(wall.Category.Id)}",
            $"o={view.GetElementOverrides(wall.Id).ProjectionLineColor.IsValid}",
            $"f={view.GetFilters().Contains(filter.Id)}");
        // Temporary View Properties discards view properties: detail level, display style, the
        // section box, category visibility and the view's filter association. It does not discard the
        // separate temporary hide/isolate mode or per-element overrides, and the app-created filter
        // element itself remains in the document.
        await Assert.That(state).IsEqualTo("d=Fine;s=Shading;b=False;i=True;c=False;o=True;f=False");
    }
}
