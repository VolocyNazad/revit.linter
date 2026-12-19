using System.ComponentModel;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the view state a pane remembers between Revit sessions: one sort and one search per table, and
/// the filters the user disabled. A table without an entry keeps its default view.
/// </summary>
public sealed class TableStateServiceTests
{
    [Fact]
    public void A_table_without_a_saved_state_keeps_its_defaults()
    {
        TableStateService service = new(new TestValueStore<TableStateSettings>());

        Assert.Null(service.GetSort(TableColumnIds.Diagnostics));
        Assert.Null(service.GetSearch(TableColumnIds.Diagnostics));
        Assert.True(service.IsFilterActive(
            TableColumnIds.Diagnostics, TableFilterGroups.TargetType, "Element"));
    }

    [Fact]
    public void A_sort_is_stored_with_its_column_and_direction()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);

        service.SetSort(TableColumnIds.DiagnosticReport, TableColumnKeys.Message, ListSortDirection.Descending);

        TableSortPreference saved = Assert.IsType<TableSortPreference>(
            service.GetSort(TableColumnIds.DiagnosticReport));
        Assert.Equal(TableColumnIds.DiagnosticReport, saved.Table);
        Assert.Equal(TableColumnKeys.Message, saved.Column);
        Assert.True(saved.Descending);
    }

    [Fact]
    public void A_second_sort_replaces_the_sort_of_the_same_table_and_keeps_another_table_apart()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        service.SetSort(TableColumnIds.Diagnostics, TableColumnKeys.Code, ListSortDirection.Ascending);
        service.SetSort(TableColumnIds.FixReport, TableColumnKeys.Created, ListSortDirection.Descending);

        service.SetSort(TableColumnIds.Diagnostics, TableColumnKeys.Severity, ListSortDirection.Descending);

        Assert.Equal(TableColumnKeys.Severity, service.GetSort(TableColumnIds.Diagnostics)!.Column);
        Assert.Equal(TableColumnKeys.Created, service.GetSort(TableColumnIds.FixReport)!.Column);
        Assert.Equal(2, store.CurrentValue.Sorts.Count);
    }

    [Fact]
    public void A_search_is_stored_with_its_switches_and_an_empty_default_search_forgets_it()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);

        service.SetSearch(TableColumnIds.IgnoreList, "wall", matchCase: true, matchWholeWord: true);

        TableSearchPreference saved = Assert.IsType<TableSearchPreference>(
            service.GetSearch(TableColumnIds.IgnoreList));
        Assert.Equal("wall", saved.Text);
        Assert.True(saved.MatchCase);
        Assert.True(saved.MatchWholeWord);

        service.SetSearch(TableColumnIds.IgnoreList, string.Empty, matchCase: false, matchWholeWord: false);

        Assert.Null(service.GetSearch(TableColumnIds.IgnoreList));
        Assert.Empty(store.CurrentValue.Searches);
    }

    [Fact]
    public void Applying_a_search_saves_the_search_and_its_history_in_one_update()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);

        service.ApplySearch(TableColumnIds.Diagnostics, "wall", matchCase: true, matchWholeWord: false);

        Assert.Equal(1, store.UpdateCount);
        Assert.True(Assert.IsType<TableSearchPreference>(
            service.GetSearch(TableColumnIds.Diagnostics)).MatchCase);
        Assert.Equal(["wall"], service.GetSearchHistory(TableColumnIds.Diagnostics));

        service.ApplySearch(TableColumnIds.Diagnostics, string.Empty, matchCase: false, matchWholeWord: false);

        Assert.Equal(2, store.UpdateCount);
        Assert.Null(service.GetSearch(TableColumnIds.Diagnostics));
        Assert.Equal(["wall"], service.GetSearchHistory(TableColumnIds.Diagnostics));
    }

    [Fact]
    public void A_table_without_a_saved_history_offers_no_search_suggestions()
    {
        TableStateService service = new(new TestValueStore<TableStateSettings>());

        Assert.Empty(service.GetSearchHistory(TableColumnIds.Diagnostics));
    }

    [Fact]
    public void Applied_searches_are_remembered_newest_first_and_deduplicated()
    {
        TableStateService service = new(new TestValueStore<TableStateSettings>());

        service.RememberSearch(TableColumnIds.Diagnostics, "wall");
        service.RememberSearch(TableColumnIds.Diagnostics, "  door  ");
        service.RememberSearch(TableColumnIds.Diagnostics, "   ");
        service.RememberSearch(TableColumnIds.Diagnostics, "WALL");

        Assert.Equal(["WALL", "door"], service.GetSearchHistory(TableColumnIds.Diagnostics));
    }

    [Fact]
    public void A_search_history_keeps_the_newest_entries_up_to_the_limit()
    {
        TableStateService service = new(new TestValueStore<TableStateSettings>());
        for (int index = 1; index <= TableStateService.SearchHistoryLimit + 2; index++)
            service.RememberSearch(TableColumnIds.Diagnostics, $"search {index}");

        IReadOnlyList<string> history = service.GetSearchHistory(TableColumnIds.Diagnostics);

        Assert.Equal(TableStateService.SearchHistoryLimit, history.Count);
        Assert.Equal($"search {TableStateService.SearchHistoryLimit + 2}", history[0]);
        Assert.Equal("search 3", history[history.Count - 1]);
    }

    [Fact]
    public void Every_table_keeps_its_own_search_history()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);

        service.RememberSearch(TableColumnIds.Diagnostics, "wall");
        service.RememberSearch(TableColumnIds.FixReport, "mark");

        Assert.Equal(["wall"], service.GetSearchHistory(TableColumnIds.Diagnostics));
        Assert.Equal(["mark"], service.GetSearchHistory(TableColumnIds.FixReport));
        Assert.Empty(service.GetSearchHistory(TableColumnIds.IgnoreList));
        Assert.Equal(2, store.CurrentValue.SearchHistories.Count);
    }

    [Fact]
    public void A_disabled_filter_is_remembered_per_table_and_group()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);

        service.SetFilterActive(
            TableColumnIds.DiagnosticReport, TableFilterGroups.Severity, "Warning", isActive: false);

        Assert.False(service.IsFilterActive(
            TableColumnIds.DiagnosticReport, TableFilterGroups.Severity, "Warning"));
        Assert.True(service.IsFilterActive(
            TableColumnIds.DiagnosticReport, TableFilterGroups.Severity, "Error"));
        Assert.True(service.IsFilterActive(
            TableColumnIds.DiagnosticReport, TableFilterGroups.Flags, "Warning"));
        Assert.Equal(["diagnostic-report/severity/Warning"], store.CurrentValue.InactiveFilters);
    }

    [Fact]
    public void ResetView_forgets_the_view_state_of_one_table_and_keeps_its_history_and_other_tables()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        service.SetSort(TableColumnIds.Diagnostics, TableColumnKeys.Code, ListSortDirection.Descending);
        service.ApplySearch(TableColumnIds.Diagnostics, "wall", matchCase: true, matchWholeWord: true);
        service.SetFilterActive(
            TableColumnIds.Diagnostics, TableFilterGroups.TargetType, "Element", isActive: false);
        service.SetFilterActive(
            TableColumnIds.DiagnosticReport, TableFilterGroups.Severity, "Warning", isActive: false);
        service.SetSort(TableColumnIds.DiagnosticReport, TableColumnKeys.Message, ListSortDirection.Ascending);

        service.ResetView(TableColumnIds.Diagnostics);

        Assert.Null(service.GetSort(TableColumnIds.Diagnostics));
        Assert.Null(service.GetSearch(TableColumnIds.Diagnostics));
        Assert.True(service.IsFilterActive(
            TableColumnIds.Diagnostics, TableFilterGroups.TargetType, "Element"));
        Assert.Equal(["wall"], service.GetSearchHistory(TableColumnIds.Diagnostics));
        Assert.Equal(TableColumnKeys.Message, service.GetSort(TableColumnIds.DiagnosticReport)!.Column);
        Assert.False(service.IsFilterActive(
            TableColumnIds.DiagnosticReport, TableFilterGroups.Severity, "Warning"));
    }

    [Fact]
    public void ResetView_of_a_default_view_writes_nothing()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);

        service.ResetView(TableColumnIds.Diagnostics);

        Assert.Equal(0, store.UpdateCount);
    }

    [Fact]
    public void Enabling_a_filter_forgets_its_stored_key()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        service.SetFilterActive(
            TableColumnIds.Diagnostics, TableFilterGroups.TargetType, "Document", isActive: false);

        service.SetFilterActive(
            TableColumnIds.Diagnostics, TableFilterGroups.TargetType, "Document", isActive: true);

        Assert.True(service.IsFilterActive(
            TableColumnIds.Diagnostics, TableFilterGroups.TargetType, "Document"));
        Assert.Empty(store.CurrentValue.InactiveFilters);
    }

}
