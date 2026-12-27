using Revit.Linter.ElementAccentor.Abstractions.Services;

namespace Revit.Linter.ElementVisualization.RevitTests;

/// <summary>
/// Covers the cleanup of the filters the app creates for a visualization: the app's own filters are
/// removed, a user filter stays.
/// </summary>
public sealed class VisualizationFiltersTests : ElementVisualizationTestBase
{
    [Test]
    public async Task DeleteStale_removes_app_filters_and_keeps_user_filters()
    {
        Document document = _document!;
        ElementId appFilterId;
        ElementId userFilterId;

        using (Transaction transaction = new(document, "Create filters"))
        {
            transaction.Start();
            SelectionFilterElement appFilter = SelectionFilterElement.Create(
                document, "Revit Linter visualization test");
            appFilter.SetElementIds([_wall!.Id]);
            appFilterId = appFilter.Id;

            SelectionFilterElement userFilter = SelectionFilterElement.Create(document, "My filter");
            userFilter.SetElementIds([_wall.Id]);
            userFilterId = userFilter.Id;
            transaction.Commit();
        }

        using (Transaction transaction = new(document, "Delete stale filters"))
        {
            transaction.Start();
            VisualizationFilters.DeleteStale(document);
            transaction.Commit();
        }

        await Assert.That(document.GetElement(appFilterId)).IsNull();
        await Assert.That(document.GetElement(userFilterId)).IsNotNull();
    }
}
