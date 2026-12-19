using Revit.Linter.Presentation.Abstractions.Services;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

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
    private readonly HistoryCollection _items;

    /// <summary>Initializes the history of a table from its saved search texts.</summary>
    /// <param name="tableState">Remembers the recent search texts between sessions.</param>
    /// <param name="tableId">The table identifier, one of <see cref="Revit.Linter.Presentation.Models.TableColumnIds"/>.</param>
    public SearchHistoryViewModel(ITableStateService tableState, string tableId)
    {
        _tableState = tableState ?? throw new ArgumentNullException(nameof(tableState));
        if (string.IsNullOrEmpty(tableId)) throw new ArgumentException("A table identifier is required.", nameof(tableId));
        _tableId = tableId;
        _items = new HistoryCollection(tableState.GetSearchHistory(tableId));
    }

    /// <summary>Gets the recent search texts of the table, newest first.</summary>
    public ObservableCollection<string> Items => _items;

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
        _items.ReplaceWith(saved);
    }

    private sealed class HistoryCollection : ObservableCollection<string>
    {
        public HistoryCollection(IEnumerable<string> items) : base(items)
        {
        }

        public void ReplaceWith(IReadOnlyList<string> items)
        {
            if (HasSameItems(items)) return;

            Items.Clear();
            for (int index = 0; index < items.Count; index++) Items.Add(items[index]);
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
            OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
            OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        }

        private bool HasSameItems(IReadOnlyList<string> items)
        {
            if (Count != items.Count) return false;
            for (int index = 0; index < items.Count; index++)
            {
                if (!string.Equals(Items[index], items[index], StringComparison.Ordinal)) return false;
            }
            return true;
        }
    }
}
