using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.Presentation.ViewModels;
using System.ComponentModel;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the shared search facade of the table panes: one property-change notification per applied
/// search text, row refreshes through the pane callback and the history exposed by the base type.
/// </summary>
public sealed class SearchPaneViewModelTests
{
    [Fact]
    public void Changing_the_search_text_notifies_once_and_refreshes_the_rows()
    {
        TestSearchPaneViewModel pane = new(CreateTableStateService());
        List<string?> changed = [];
        pane.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        pane.SearchField = "wall";

        Assert.Equal(["SearchField"], changed);
        Assert.Equal(1, pane.ChangedCount);
        Assert.Equal("wall", pane.SearchField);
        Assert.Equal(["wall"], pane.SearchHistory);
        Assert.Equal(1, pane.TextChangedCount);
        Assert.Equal("wall", pane.LastText);
    }

    [Fact]
    public void Changing_a_search_switch_refreshes_without_reraising_the_search_text()
    {
        TestSearchPaneViewModel pane = new(CreateTableStateService());
        List<string?> changed = [];
        pane.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        pane.SearchOptions.MatchCase = true;

        Assert.Empty(changed);
        Assert.Equal(1, pane.ChangedCount);
        Assert.True(pane.SearchOptions.MatchCase);
        Assert.Equal(0, pane.TextChangedCount);
    }

    [Fact]
    public void Restoring_the_search_keeps_the_saved_search_without_writing_it_back()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        service.ApplySearch(TableColumnIds.Diagnostics, "door", matchCase: true, matchWholeWord: false);
        int updates = store.UpdateCount;
        TestSearchPaneViewModel pane = new(service);

        pane.RestoreSearchForTest();

        Assert.Equal("door", pane.SearchField);
        Assert.True(pane.SearchOptions.MatchCase);
        Assert.Equal(["door"], pane.SearchHistory);
        Assert.False(pane.IsRestoringSearchForTest);
        Assert.Equal(updates, store.UpdateCount);
        Assert.Equal(2, pane.ChangedCount);
        Assert.Equal(1, pane.TextChangedCount);
    }

    [Fact]
    public void Suppressing_saving_keeps_the_saved_search_during_a_reset()
    {
        TableStateService service = CreateTableStateService();
        service.SetSearch(TableColumnIds.Diagnostics, "wall", matchCase: false, matchWholeWord: false);
        TestSearchPaneViewModel pane = new(service);
        pane.RestoreSearchForTest();

        using (pane.SuppressSavingForTest()) pane.SearchField = string.Empty;

        Assert.Equal("wall", service.GetSearch(TableColumnIds.Diagnostics)!.Text);
    }

    [Fact]
    public void ResetViewCommand_clears_the_saved_view_and_keeps_the_search_history()
    {
        TableStateService service = CreateTableStateService();
        service.ApplySearch(TableColumnIds.Diagnostics, "door", matchCase: true, matchWholeWord: true);
        service.SetSort(TableColumnIds.Diagnostics, TableColumnKeys.Code, ListSortDirection.Descending);
        service.SetFilterActive(
            TableColumnIds.Diagnostics, TableFilterGroups.TargetType, "Document", isActive: false);
        TestSearchPaneViewModel pane = new(service);
        pane.RestoreSearchForTest();

        pane.ResetViewCommand.Execute(null);

        Assert.Equal(1, pane.ResetViewCount);
        Assert.Equal(string.Empty, pane.SearchField);
        Assert.False(pane.SearchOptions.MatchCase);
        Assert.False(pane.SearchOptions.MatchWholeWord);
        Assert.Null(service.GetSort(TableColumnIds.Diagnostics));
        Assert.Null(service.GetSearch(TableColumnIds.Diagnostics));
        Assert.True(service.IsFilterActive(
            TableColumnIds.Diagnostics, TableFilterGroups.TargetType, "Document"));
        Assert.Equal(["door"], pane.SearchHistory);
        Assert.Equal(["door"], service.GetSearchHistory(TableColumnIds.Diagnostics));
    }

    private static TableStateService CreateTableStateService()
        => new(new TestValueStore<TableStateSettings>());

    private sealed class TestSearchPaneViewModel : SearchPaneViewModel
    {
        public TestSearchPaneViewModel(TableStateService tableState)
            : base(new SilentRevitEventSource(), tableState, TableColumnIds.Diagnostics)
        {
        }

        public int ChangedCount { get; private set; }

        public int ResetViewCount { get; private set; }

        public int TextChangedCount { get; private set; }

        public string? LastText { get; private set; }

        public bool IsRestoringSearchForTest => IsRestoringSearch;

        public void RestoreSearchForTest() => RestoreSearch();

        public IDisposable SuppressSavingForTest() => SuppressSearchSaving();

        protected override void OnResetView()
        {
            ResetViewCount++;
            ResetViewState();
            ResetSearch();
        }

        protected override void OnSearchChanged() => ChangedCount++;

        protected override void OnRevitChanged(RevitEventType revitEventType)
        {
        }

        protected override void OnSearchTextChanged(string value)
        {
            TextChangedCount++;
            LastText = value;
        }
    }
}
