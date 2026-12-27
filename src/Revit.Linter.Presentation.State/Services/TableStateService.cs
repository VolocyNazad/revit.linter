using System.ComponentModel;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Services;

/// <summary>
/// Keeps the saved table view and persists it to <c>tables.yml</c>.
/// </summary>
/// <remarks>
/// Only a non-default view is stored: a table without an entry keeps its default search, filters and sort.
/// The service reads the current settings on every call, so a file changed externally is used by the next
/// table that asks for its state.
/// </remarks>
public sealed class TableStateService : ITableStateService
{
    /// <summary>The number of recent search texts one table remembers.</summary>
    public const int SearchHistoryLimit = 10;

    private readonly IValueStore<TableStateSettings> _store;

    /// <summary>Initializes the service from the saved table settings.</summary>
    /// <param name="store">Persists the table view state.</param>
    public TableStateService(IValueStore<TableStateSettings> store)
        => _store = store ?? throw new ArgumentNullException(nameof(store));

    /// <inheritdoc />
    public TableSortPreference? GetSort(string tableId) =>
        _store.CurrentValue.Sorts.FirstOrDefault(
            sort => string.Equals(sort.Table, tableId, StringComparison.Ordinal));

    /// <inheritdoc />
    public void SetSort(string tableId, string columnKey, ListSortDirection direction) =>
        _store.Update(settings =>
        {
            settings.Sorts.RemoveAll(sort => string.Equals(sort.Table, tableId, StringComparison.Ordinal));
            settings.Sorts.Add(new TableSortPreference
            {
                Table = tableId,
                Column = columnKey,
                Descending = direction == ListSortDirection.Descending,
            });
        });

    /// <inheritdoc />
    public TableSearchPreference? GetSearch(string tableId) =>
        _store.CurrentValue.Searches.FirstOrDefault(
            search => string.Equals(search.Table, tableId, StringComparison.Ordinal));

    /// <inheritdoc />
    public void SetSearch(string tableId, string text, bool matchCase, bool matchWholeWord) =>
        _store.Update(settings => UpdateSearch(settings, tableId, text, matchCase, matchWholeWord));

    /// <inheritdoc />
    public void ApplySearch(string tableId, string text, bool matchCase, bool matchWholeWord) =>
        _store.Update(settings =>
        {
            UpdateSearch(settings, tableId, text, matchCase, matchWholeWord);
            UpdateSearchHistory(settings, tableId, text);
        });

    /// <inheritdoc />
    public IReadOnlyList<string> GetSearchHistory(string tableId) =>
        _store.CurrentValue.SearchHistories
            .FirstOrDefault(history => string.Equals(history.Table, tableId, StringComparison.Ordinal))
            ?.Texts ?? [];

    /// <inheritdoc />
    public void RememberSearch(string tableId, string text)
    {
        string entry = text.Trim();
        if (entry.Length == 0) return;

        TableSearchHistory? current = _store.CurrentValue.SearchHistories
            .FirstOrDefault(history => string.Equals(history.Table, tableId, StringComparison.Ordinal));
        if (current is { Texts.Count: > 0 }
            && string.Equals(current.Texts[0], entry, StringComparison.Ordinal)) return;

        _store.Update(settings => UpdateSearchHistory(settings, tableId, entry));
    }

    private static void UpdateSearch(
        TableStateSettings settings, string tableId, string text, bool matchCase, bool matchWholeWord)
    {
        settings.Searches.RemoveAll(search => string.Equals(search.Table, tableId, StringComparison.Ordinal));
        if (string.IsNullOrEmpty(text) && !matchCase && !matchWholeWord) return;

        settings.Searches.Add(new TableSearchPreference
        {
            Table = tableId,
            Text = text,
            MatchCase = matchCase,
            MatchWholeWord = matchWholeWord,
        });
    }

    private static void UpdateSearchHistory(TableStateSettings settings, string tableId, string text)
    {
        string entry = text.Trim();
        if (entry.Length == 0) return;

        TableSearchHistory? history = settings.SearchHistories
            .FirstOrDefault(item => string.Equals(item.Table, tableId, StringComparison.Ordinal));
        if (history is null)
        {
            history = new TableSearchHistory { Table = tableId };
            settings.SearchHistories.Add(history);
        }
        else if (history.Texts.Count > 0
            && string.Equals(history.Texts[0], entry, StringComparison.Ordinal)) return;

        history.Texts.RemoveAll(
            existing => string.Equals(existing, entry, StringComparison.OrdinalIgnoreCase));
        history.Texts.Insert(0, entry);
        if (history.Texts.Count > SearchHistoryLimit)
            history.Texts.RemoveRange(SearchHistoryLimit, history.Texts.Count - SearchHistoryLimit);
    }

    /// <inheritdoc />
    public bool IsFilterActive(string tableId, string filterGroup, string filterKey) =>
        !_store.CurrentValue.InactiveFilters.Contains(
            GetFilterKey(tableId, filterGroup, filterKey), StringComparer.Ordinal);

    /// <inheritdoc />
    public void SetFilterActive(string tableId, string filterGroup, string filterKey, bool isActive) =>
        _store.Update(settings =>
        {
            string key = GetFilterKey(tableId, filterGroup, filterKey);
            if (isActive)
            {
                settings.InactiveFilters.RemoveAll(stored => string.Equals(stored, key, StringComparison.Ordinal));
                return;
            }

            if (!settings.InactiveFilters.Contains(key, StringComparer.Ordinal))
                settings.InactiveFilters.Add(key);
        });

    /// <inheritdoc />
    public void ResetView(string tableId)
    {
        string filterPrefix = tableId + "/";
        TableStateSettings current = _store.CurrentValue;
        bool hasSavedView = current.Sorts.Any(sort => string.Equals(sort.Table, tableId, StringComparison.Ordinal))
            || current.Searches.Any(search => string.Equals(search.Table, tableId, StringComparison.Ordinal))
            || current.InactiveFilters.Any(key => key.StartsWith(filterPrefix, StringComparison.Ordinal));
        if (!hasSavedView) return;

        _store.Update(settings =>
        {
            settings.Sorts.RemoveAll(sort => string.Equals(sort.Table, tableId, StringComparison.Ordinal));
            settings.Searches.RemoveAll(search => string.Equals(search.Table, tableId, StringComparison.Ordinal));
            settings.InactiveFilters.RemoveAll(key => key.StartsWith(filterPrefix, StringComparison.Ordinal));
        });
    }

    private static string GetFilterKey(string tableId, string filterGroup, string filterKey) =>
        $"{tableId}/{filterGroup}/{filterKey}";
}
