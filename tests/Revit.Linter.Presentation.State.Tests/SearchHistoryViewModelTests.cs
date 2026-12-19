using System.Collections.Specialized;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the search history shown under a search box: it loads the saved texts of its own table,
/// follows the newest applied search and ignores a blank search.
/// </summary>
public sealed class SearchHistoryViewModelTests
{
    [Fact]
    public void The_history_starts_with_the_saved_texts_of_its_table()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        service.RememberSearch(TableColumnIds.Diagnostics, "old");
        service.RememberSearch(TableColumnIds.Diagnostics, "newer");
        service.RememberSearch(TableColumnIds.Diagnostics, "newest");

        SearchHistoryViewModel history = new(service, TableColumnIds.Diagnostics);

        Assert.Equal(["newest", "newer", "old"], history.Items);
    }

    [Fact]
    public void Remembering_a_search_puts_it_first_and_updates_the_items()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        SearchHistoryViewModel history = new(service, TableColumnIds.Diagnostics);

        history.Remember("wall");
        history.Remember("door");
        history.Remember("wall");

        Assert.Equal(["wall", "door"], history.Items);
        Assert.Equal(["wall", "door"], service.GetSearchHistory(TableColumnIds.Diagnostics));
    }

    [Fact]
    public void Refresh_reads_a_search_stored_by_the_table_state_service()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        SearchHistoryViewModel history = new(service, TableColumnIds.Diagnostics);
        service.ApplySearch(TableColumnIds.Diagnostics, "wall", matchCase: false, matchWholeWord: false);

        history.Refresh();

        Assert.Equal(["wall"], history.Items);
    }

    [Fact]
    public void Refresh_replaces_the_items_in_one_reset_notification()
    {
        TableStateService service = new(new TestValueStore<TableStateSettings>());
        service.RememberSearch(TableColumnIds.Diagnostics, "old");
        SearchHistoryViewModel history = new(service, TableColumnIds.Diagnostics);
        List<NotifyCollectionChangedAction> actions = [];
        history.Items.CollectionChanged += (_, args) => actions.Add(args.Action);

        service.RememberSearch(TableColumnIds.Diagnostics, "new");
        history.Refresh();

        Assert.Equal(["new", "old"], history.Items);
        Assert.Equal([NotifyCollectionChangedAction.Reset], actions);
    }

    [Fact]
    public void Refresh_with_the_same_items_does_not_notify()
    {
        TableStateService service = new(new TestValueStore<TableStateSettings>());
        service.RememberSearch(TableColumnIds.Diagnostics, "wall");
        SearchHistoryViewModel history = new(service, TableColumnIds.Diagnostics);
        int changes = 0;
        history.Items.CollectionChanged += (_, _) => changes++;

        history.Refresh();

        Assert.Equal(["wall"], history.Items);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void A_blank_search_is_not_added_to_the_history()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        SearchHistoryViewModel history = new(service, TableColumnIds.Diagnostics);
        history.Remember("wall");
        int changes = 0;
        history.Items.CollectionChanged += (_, _) => changes++;

        history.Remember("   ");

        Assert.Equal(["wall"], history.Items);
        Assert.Equal(0, changes);
    }
}
