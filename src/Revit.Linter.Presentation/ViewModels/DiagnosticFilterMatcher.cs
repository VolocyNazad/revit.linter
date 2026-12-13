namespace Revit.Linter.Presentation.ViewModels;

/// <summary>
/// Matches a row against one group of pane filters.
/// </summary>
public static class DiagnosticFilterMatcher
{
    /// <summary>
    /// Returns whether the row passes an active filter of the group.
    /// </summary>
    /// <typeparam name="TItem">The row type the filters apply to.</typeparam>
    /// <param name="filters">The filters of one group.</param>
    /// <param name="item">The row to check.</param>
    /// <returns>True when an active filter accepts the row, or when the group has no filters at all.</returns>
    /// <remarks>
    /// An empty group lets every row through. A pane builds its groups from the rows it shows, so the
    /// first rows of a run arrive before their groups exist; they must stay visible instead of being
    /// rejected by an empty group.
    /// </remarks>
    public static bool Matches<TItem>(IEnumerable<IDiagnosticFilter<TItem>> filters, TItem item)
    {
        bool hasFilter = false;
        foreach (IDiagnosticFilter<TItem> filter in filters)
        {
            hasFilter = true;
            if (filter.IsActive && filter.IsValid(item)) return true;
        }

        return !hasFilter;
    }
}
