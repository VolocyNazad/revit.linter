using Revit.Linter.Presentation.Abstractions.Services;
using System.Collections.ObjectModel;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>
/// Keeps the recent search texts of one table and offers them to its search box.
/// </summary>
/// <remarks>
/// Every table has its own history. The view model mirrors the texts the table state service stores,
/// so the search box can show them with a plain binding and update as soon as a search is applied.
/// </remarks>
public sealed class SearchHistoryViewModel
{
    private readonly ITableStateService _tableState;
    private readonly string _tableId;

    /// <summary>Initializes the history of a table from its saved search texts.</summary>
    /// <param name="tableState">Remembers the recent search texts between sessions.</param>
    /// <param name="tableId">The table identifier, one of <see cref="Revit.Linter.Presentation.Models.TableColumnIds"/>.</param>
    public SearchHistoryViewModel(ITableStateService tableState, string tableId)
    {
        _tableState = tableState ?? throw new ArgumentNullException(nameof(tableState));
        if (string.IsNullOrEmpty(tableId)) throw new ArgumentException("A table identifier is required.", nameof(tableId));
        _tableId = tableId;
        Items = new ObservableCollection<string>(tableState.GetSearchHistory(tableId));
    }

    /// <summary>Gets the recent search texts of the table, newest first.</summary>
    public ObservableCollection<string> Items { get; }

    /// <summary>Stores an applied search text as the newest entry of the history.</summary>
    /// <param name="searchText">The search text that was applied; a blank text is ignored.</param>
    public void Remember(string searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText)) return;

        _tableState.RememberSearch(_tableId, searchText);
        Refresh();
    }

    /// <summary>Reloads the items from the search history stored by the table state service.</summary>
    public void Refresh()
    {
        IReadOnlyList<string> saved = _tableState.GetSearchHistory(_tableId);
        if (Items.SequenceEqual(saved, StringComparer.Ordinal)) return;

        Items.Clear();
        foreach (string text in saved) Items.Add(text);
    }
}
