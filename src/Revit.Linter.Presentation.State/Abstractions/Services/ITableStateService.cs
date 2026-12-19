using System.ComponentModel;
using Revit.Linter.Presentation.Models;

namespace Revit.Linter.Presentation.Abstractions.Services;

/// <summary>
/// Remembers the search, the filters and the sort order of the linter tables between Revit sessions.
/// </summary>
/// <remarks>
/// The service stores one view state per table. A table without a saved state keeps its default view,
/// which is an empty search, every filter enabled and the default sort order.
/// </remarks>
public interface ITableStateService
{
    /// <summary>Gets the saved sort order of a table.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <returns>The saved sort order, or <see langword="null"/> when the table keeps its default order.</returns>
    TableSortPreference? GetSort(string tableId);

    /// <summary>Stores the column and direction a table is sorted by.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <param name="columnKey">The column key, one of <see cref="TableColumnKeys"/>.</param>
    /// <param name="direction">The direction the column is sorted by.</param>
    void SetSort(string tableId, string columnKey, ListSortDirection direction);

    /// <summary>Gets the saved search of a table.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <returns>The saved search, or <see langword="null"/> when the search box is empty.</returns>
    TableSearchPreference? GetSearch(string tableId);

    /// <summary>Stores the search text and the two search switches of a table.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <param name="text">The text of the search box.</param>
    /// <param name="matchCase">Whether the search matches the case of the text.</param>
    /// <param name="matchWholeWord">Whether the search matches whole words only.</param>
    void SetSearch(string tableId, string text, bool matchCase, bool matchWholeWord);

    /// <summary>
    /// Stores the search text, the two search switches and the applied search text in the table history.
    /// </summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <param name="text">The applied search text; a blank text is not added to the history.</param>
    /// <param name="matchCase">Whether the search matches the case of the text.</param>
    /// <param name="matchWholeWord">Whether the search matches whole words only.</param>
    /// <remarks>Both parts of the view state are saved in one store update.</remarks>
    void ApplySearch(string tableId, string text, bool matchCase, bool matchWholeWord);

    /// <summary>Gets the recent search texts of a table, newest first.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <returns>The remembered search texts, or an empty list when the table has no history.</returns>
    IReadOnlyList<string> GetSearchHistory(string tableId);

    /// <summary>Stores an applied search text as the newest entry of the table history.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <param name="text">The search text that was applied; a blank text is ignored.</param>
    /// <remarks>
    /// The text is trimmed, a duplicate of an earlier entry moves to the front, and the history keeps at
    /// most 10 entries.
    /// </remarks>
    void RememberSearch(string tableId, string text);

    /// <summary>Checks whether a filter is enabled.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <param name="filterGroup">The filter group, one of <see cref="TableFilterGroups"/>.</param>
    /// <param name="filterKey">The key of the filter inside its group.</param>
    /// <returns><see langword="true"/> when the filter was never disabled.</returns>
    bool IsFilterActive(string tableId, string filterGroup, string filterKey);

    /// <summary>Enables or disables a filter and stores the choice for the user.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <param name="filterGroup">The filter group, one of <see cref="TableFilterGroups"/>.</param>
    /// <param name="filterKey">The key of the filter inside its group.</param>
    /// <param name="isActive">Whether the filter should let its rows through.</param>
    void SetFilterActive(string tableId, string filterGroup, string filterKey, bool isActive);

    /// <summary>Forgets the saved sort, search and disabled filters of one table.</summary>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <remarks>The recent search history of the table is kept: it is a list of suggestions, not part of the view.</remarks>
    void ResetView(string tableId);
}
