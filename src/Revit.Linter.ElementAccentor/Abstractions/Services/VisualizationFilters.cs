namespace Revit.Linter.ElementAccentor.Abstractions.Services;

/// <summary>Finds and removes the temporary filters the app creates for a visualization.</summary>
public static class VisualizationFilters
{
    private const string NamePrefix = "Revit Linter visualization ";

    /// <summary>Deletes the app-created filters that a failed restore could leave behind.</summary>
    /// <remarks>
    /// Temporary View Properties discards the association between the view and its filters, but the
    /// filter elements stay in the document. They are removed by the name the app gives them.
    /// </remarks>
    public static void DeleteStale(Document document)
    {
        List<ElementId> filters = new FilteredElementCollector(document)
            .OfClass(typeof(SelectionFilterElement))
            .Cast<SelectionFilterElement>()
            .Where(filter => filter.Name.StartsWith(NamePrefix, StringComparison.Ordinal))
            .Select(filter => filter.Id)
            .ToList();
        if (filters.Count > 0)
            document.Delete(filters);
    }
}
