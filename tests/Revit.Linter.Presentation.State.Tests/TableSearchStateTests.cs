using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the shared search state of a table: it restores the saved search and switches, stores the
/// applied search and its history, and keeps the saved view during a temporary reset.
/// </summary>
public sealed class TableSearchStateTests
{
    [Fact]
    public void Restore_loads_the_saved_search_and_switches_and_adds_the_text_to_the_history()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        service.SetSearch(TableColumnIds.Diagnostics, "wall", matchCase: true, matchWholeWord: true);
        TableSearchState state = new(service, TableColumnIds.Diagnostics);

        state.Restore();

        Assert.Equal("wall", state.SearchField);
        Assert.True(state.SearchOptions.MatchCase);
        Assert.True(state.SearchOptions.MatchWholeWord);
        Assert.Equal(["wall"], state.SearchHistory);
        Assert.Equal(["wall"], service.GetSearchHistory(TableColumnIds.Diagnostics));
    }

    [Fact]
    public void A_table_without_a_saved_search_keeps_the_default_search()
    {
        TableStateService service = new(new TestValueStore<TableStateSettings>());
        TableSearchState state = new(service, TableColumnIds.Diagnostics);

        state.Restore();

        Assert.Equal(string.Empty, state.SearchField);
        Assert.False(state.SearchOptions.MatchCase);
        Assert.False(state.SearchOptions.MatchWholeWord);
        Assert.Empty(state.SearchHistory);
    }

    [Fact]
    public void Changing_the_text_and_switches_updates_the_saved_search_and_notifies_the_pane()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        int changed = 0;
        string? lastText = null;
        TableSearchState state = new(
            service,
            TableColumnIds.Diagnostics,
            () => changed++,
            value => lastText = value);

        state.SearchField = "wall";

        Assert.Equal(1, changed);
        Assert.Equal("wall", lastText);
        Assert.Equal("wall", service.GetSearch(TableColumnIds.Diagnostics)!.Text);
        Assert.Equal(["wall"], state.SearchHistory);

        state.SearchOptions.MatchCase = true;

        TableSearchPreference saved = Assert.IsType<TableSearchPreference>(
            service.GetSearch(TableColumnIds.Diagnostics));
        Assert.True(saved.MatchCase);
        Assert.False(saved.MatchWholeWord);
        Assert.Equal(2, changed);
        Assert.Equal("wall", lastText);
        Assert.Equal(["wall"], state.SearchHistory);
    }

    [Fact]
    public void Changing_the_search_text_raises_the_search_field_changed_event_once()
    {
        TableStateService service = new(new TestValueStore<TableStateSettings>());
        TableSearchState state = new(service, TableColumnIds.Diagnostics);
        int changed = 0;
        state.SearchFieldChanged += () => changed++;

        state.SearchField = "wall";
        state.SearchField = "wall";

        Assert.Equal(1, changed);
    }

    [Fact]
    public void Restoring_an_applied_search_does_not_write_the_search_back()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        service.ApplySearch(TableColumnIds.Diagnostics, "wall", matchCase: true, matchWholeWord: false);
        int updates = store.UpdateCount;
        TableSearchState state = new(service, TableColumnIds.Diagnostics);

        state.Restore();

        Assert.Equal(updates, store.UpdateCount);
        Assert.Equal("wall", state.SearchField);
        Assert.True(state.SearchOptions.MatchCase);
    }

    [Fact]
    public void Suppressing_saving_keeps_the_saved_search_during_a_reset()
    {
        TestValueStore<TableStateSettings> store = new();
        TableStateService service = new(store);
        service.SetSearch(TableColumnIds.Diagnostics, "wall", matchCase: false, matchWholeWord: false);
        TableSearchState state = new(service, TableColumnIds.Diagnostics);
        state.Restore();

        using (state.SuppressSaving())
        {
            state.SearchField = string.Empty;
            state.SearchOptions.MatchCase = true;
        }

        TableSearchPreference saved = Assert.IsType<TableSearchPreference>(
            service.GetSearch(TableColumnIds.Diagnostics));
        Assert.Equal("wall", saved.Text);
        Assert.False(saved.MatchCase);

        state.SearchField = "door";

        Assert.Equal("door", service.GetSearch(TableColumnIds.Diagnostics)!.Text);
        Assert.Equal(["door", "wall"], state.SearchHistory);
    }
}
