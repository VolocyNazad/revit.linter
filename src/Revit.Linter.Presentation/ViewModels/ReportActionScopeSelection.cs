namespace Revit.Linter.Presentation.ViewModels;

/// <summary>
/// Selects the rows of a report that an action in one scope applies to.
/// </summary>
public static class ReportActionScopeSelection
{
    /// <summary>
    /// Returns the rows of the scope that satisfy the action predicate, in source order and without duplicates.
    /// </summary>
    /// <typeparam name="TItem">The row type of the report.</typeparam>
    /// <typeparam name="TElementKey">The type of the target element identifier.</typeparam>
    /// <param name="scope">The scope the user selected.</param>
    /// <param name="allRows">Every row of the report.</param>
    /// <param name="visibleRows">The rows the table shows after the current search and filters.</param>
    /// <param name="selectedRows">The rows selected in the table.</param>
    /// <param name="elementIds">The target element identifiers of the selected elements or the active view; unused by other scopes.</param>
    /// <param name="targetElementKey">Returns the target element identifier of a row, or <see langword="null"/> when the row has none.</param>
    /// <param name="isRelevant">Checks whether a row belongs to the action, for example whether it has the same check code and document.</param>
    /// <returns>The rows the action applies to.</returns>
    /// <remarks>
    /// The selected-elements and active-view scopes read the element identifiers from
    /// <paramref name="elementIds"/> and filter <paramref name="allRows"/>, not only the visible rows, so a table
    /// filter does not silently narrow an element scope. An empty or absent element set yields no rows for those
    /// scopes. Rows that appear in more than one input are returned once.
    /// </remarks>
    public static IReadOnlyList<TItem> Select<TItem, TElementKey>(
        ReportActionScope scope,
        IEnumerable<TItem> allRows,
        IEnumerable<TItem> visibleRows,
        IEnumerable<TItem> selectedRows,
        IEnumerable<TElementKey>? elementIds,
        Func<TItem, TElementKey?> targetElementKey,
        Func<TItem, bool> isRelevant)
        where TItem : class
        where TElementKey : class
    {
        if (allRows is null) throw new ArgumentNullException(nameof(allRows));
        if (visibleRows is null) throw new ArgumentNullException(nameof(visibleRows));
        if (selectedRows is null) throw new ArgumentNullException(nameof(selectedRows));
        if (targetElementKey is null) throw new ArgumentNullException(nameof(targetElementKey));
        if (isRelevant is null) throw new ArgumentNullException(nameof(isRelevant));

        IEnumerable<TItem> candidates = scope switch
        {
            ReportActionScope.VisibleRows => visibleRows,
            ReportActionScope.SelectedRows => selectedRows,
            ReportActionScope.AllFindings => allRows,
            ReportActionScope.SelectedElements or ReportActionScope.ActiveView => SelectByElementIds(
                allRows, elementIds, targetElementKey),
            _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, null)
        };

        return candidates.Where(isRelevant).Distinct().ToArray();
    }

    private static IEnumerable<TItem> SelectByElementIds<TItem, TElementKey>(
        IEnumerable<TItem> allRows,
        IEnumerable<TElementKey>? elementIds,
        Func<TItem, TElementKey?> targetElementKey)
        where TElementKey : class
    {
        if (elementIds is null) return Array.Empty<TItem>();

        ISet<TElementKey> accepted =
            elementIds as ISet<TElementKey> ?? new HashSet<TElementKey>(elementIds);
        if (accepted.Count == 0) return Array.Empty<TItem>();
        return allRows.Where(row => targetElementKey(row) is { } key && accepted.Contains(key));
    }
}
