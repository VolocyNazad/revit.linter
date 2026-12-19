using CommunityToolkit.Mvvm.ComponentModel;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using System.Collections.ObjectModel;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>
/// Holds the search text, the search switches and the recent search history of one table.
/// </summary>
/// <remarks>
/// Every table has its own search state. The state saves the applied search through
/// <see cref="ITableStateService"/>, keeps the history shown by the search box and restores the saved
/// search when the pane initializes. The pane supplies callbacks that refresh its rows and publish
/// the change, so the state itself knows nothing about the table contents.
/// </remarks>
public sealed partial class TableSearchState : ObservableObject
{
    private readonly ITableStateService _tableState;
    private readonly string _tableId;
    private readonly SearchHistoryViewModel _searchHistory;
    private readonly Action? _changed;
    private readonly Action<string>? _textChanged;
    private bool _isRestoring;
    private int _saveSuppression;

    /// <summary>Initializes the search state of one table.</summary>
    /// <param name="tableState">Remembers the search and the history between sessions.</param>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    /// <param name="changed">Runs after the search text or a switch changes, so the pane refreshes its rows.</param>
    /// <param name="textChanged">Runs after the search text changes, so the pane can publish the new text.</param>
    public TableSearchState(
        ITableStateService tableState,
        string tableId,
        Action? changed = null,
        Action<string>? textChanged = null)
    {
        _tableState = tableState ?? throw new ArgumentNullException(nameof(tableState));
        if (string.IsNullOrEmpty(tableId)) throw new ArgumentException("A table identifier is required.", nameof(tableId));
        _tableId = tableId;
        _changed = changed;
        _textChanged = textChanged;
        _searchHistory = new(tableState, tableId);
        SearchOptions = new SearchOptionsViewModel(OnSearchOptionsChanged);
    }

    /// <summary>Raised when <see cref="SearchField"/> changes, so the owning pane can notify its bindings.</summary>
    public event Action? SearchFieldChanged;

    /// <summary>Gets or sets the text of the search box.</summary>
    [ObservableProperty]
    public partial string SearchField { get; set; } = string.Empty;

    partial void OnSearchFieldChanged(string value)
    {
        SearchFieldChanged?.Invoke();
        _changed?.Invoke();
        _textChanged?.Invoke(value);
        SaveSearch(remember: true);
    }

    /// <summary>Gets the recent search texts of the table, newest first.</summary>
    public ObservableCollection<string> SearchHistory => _searchHistory.Items;

    /// <summary>Gets the switches that match the case and the whole words of the search text.</summary>
    public SearchOptionsViewModel SearchOptions { get; }

    /// <summary>Gets whether the state is restoring the saved search of the table.</summary>
    public bool IsRestoring => _isRestoring;

    /// <summary>Restores the saved search text and switches and adds the text to the history.</summary>
    /// <remarks>
    /// A table without a saved search keeps the empty search and both switches off. The restored
    /// search is not written back; only the history remembers its text.
    /// </remarks>
    public void Restore()
    {
        TableSearchPreference? search = _tableState.GetSearch(_tableId);
        if (search is null) return;

        _searchHistory.Remember(search.Text);

        _isRestoring = true;
        try
        {
            SearchOptions.MatchCase = search.MatchCase;
            SearchOptions.MatchWholeWord = search.MatchWholeWord;
            SearchField = search.Text;
        }
        finally
        {
            _isRestoring = false;
        }
    }

    /// <summary>Stops storing changes until the returned scope is disposed.</summary>
    /// <returns>A scope that resumes storing when it is disposed.</returns>
    /// <remarks>
    /// A pane that resets its whole view turns this on while it changes the search and the filters,
    /// so the reset does not replace the saved view.
    /// </remarks>
    public IDisposable SuppressSaving()
    {
        _saveSuppression++;
        return new SaveSuppression(this);
    }

    private void OnSearchOptionsChanged()
    {
        _changed?.Invoke();
        SaveSearch();
    }

    private void SaveSearch(bool remember = false)
    {
        if (_isRestoring || _saveSuppression > 0) return;

        if (remember)
        {
            _tableState.ApplySearch(
                _tableId, SearchField, SearchOptions.MatchCase, SearchOptions.MatchWholeWord);
            _searchHistory.Refresh();
        }
        else
        {
            _tableState.SetSearch(
                _tableId, SearchField, SearchOptions.MatchCase, SearchOptions.MatchWholeWord);
        }
    }

    private sealed class SaveSuppression(TableSearchState state) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            state._saveSuppression--;
        }
    }
}
