using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using System.Collections.ObjectModel;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>
/// Shared search state of a table pane: the search text, the search switches and their history.
/// </summary>
/// <remarks>
/// The two list panes and the two report panes show the same search box, so they expose the same
/// bindings and callbacks through one base instead of copying the forwarding properties into every
/// view model. A derived pane refreshes its rows when <see cref="OnSearchChanged"/> runs.
/// </remarks>
public abstract class SearchPaneViewModel : RevitInteractionViewModel
{
    private readonly TableSearchState _searchState;

    /// <summary>Initializes the shared search state of a table pane.</summary>
    /// <param name="revitEventSource">Publishes the Revit application events the pane observes.</param>
    /// <param name="tableState">Remembers the search and the history between sessions.</param>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    protected SearchPaneViewModel(
        IRevitEventSource revitEventSource,
        ITableStateService tableState,
        string tableId) : base(revitEventSource)
    {
        _searchState = new(tableState, tableId, OnSearchChanged, OnSearchTextChanged);
        _searchState.SearchFieldChanged += OnSearchFieldChanged;
    }

    /// <summary>Gets or sets the text of the search box.</summary>
    public string SearchField
    {
        get => _searchState.SearchField;
        set => _searchState.SearchField = value;
    }

    /// <summary>Gets the recent search texts of the table search box, newest first.</summary>
    public ObservableCollection<string> SearchHistory => _searchState.SearchHistory;

    /// <summary>Gets the switches that match the case and the whole words of the search text.</summary>
    public SearchOptionsViewModel SearchOptions => _searchState.SearchOptions;

    /// <summary>Restores the saved search text and switches and adds the text to the history.</summary>
    protected void RestoreSearch() => _searchState.Restore();

    /// <summary>Gets whether the state is restoring the saved search of the table.</summary>
    protected bool IsRestoringSearch => _searchState.IsRestoring;

    /// <summary>Stops storing search changes until the returned scope is disposed.</summary>
    /// <returns>A scope that resumes storing when it is disposed.</returns>
    protected IDisposable SuppressSearchSaving() => _searchState.SuppressSaving();

    /// <summary>Refreshes the rows of the pane after the search text or a switch changes.</summary>
    protected abstract void OnSearchChanged();

    /// <summary>Responds to a changed search text before it is saved.</summary>
    /// <param name="value">The new search text.</param>
    protected virtual void OnSearchTextChanged(string value)
    {
    }

    private void OnSearchFieldChanged() => OnPropertyChanged(nameof(SearchField));
}
