using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;

namespace Revit.Linter.Presentation.Services;

/// <summary>Holds the inline alerts of the whole add-in in one place.</summary>
/// <remarks>
/// The service keeps the alerts and their callbacks; it raises no UI and runs no dispatcher, so a caller on a
/// background thread stays responsible for marshalling <see cref="Changed"/> to the interface. An alert is
/// removed before its callback runs, so a callback that shows the alert again replaces a gone alert instead of
/// stacking a second one.
/// </remarks>
internal sealed class AlertService : IAlertService
{
    private readonly object _sync = new();
    private readonly List<Entry> _entries = [];

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<Alert> GetAlerts(AlertPlacement placement)
    {
        lock (_sync)
            return _entries.Where(entry => entry.Placement == placement).Select(entry => entry.Alert).ToArray();
    }

    /// <inheritdoc />
    public void Show(AlertRequest request)
    {
        if (request is null) throw new ArgumentNullException(nameof(request));
        if (string.IsNullOrWhiteSpace(request.Id))
            throw new ArgumentException("The alert identity is required.", nameof(request));
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException("The alert title is required.", nameof(request));

        var alert = new Alert(
            request.Id,
            request.Severity,
            request.Title,
            request.Message ?? string.Empty,
            request.ActionText,
            request.IsDismissible,
            request.SecondaryActionText);
        var entry = new Entry(
            alert,
            request.Placement,
            request.OnAction,
            request.OnSecondaryAction,
            request.OnDismiss);
        lock (_sync)
        {
            int index = IndexOf(request.Id);
            if (index >= 0) _entries[index] = entry;
            else _entries.Add(entry);
        }

        RaiseChanged();
    }

    /// <inheritdoc />
    public void Dismiss(string id) => Remove(id, action => action.OnDismiss);

    /// <inheritdoc />
    public void InvokeAction(string id) => Remove(id, action => action.OnAction);

    /// <inheritdoc />
    public void InvokeSecondaryAction(string id) => Remove(id, action => action.OnSecondaryAction);

    private void Remove(string id, Func<Entry, Action?> select)
    {
        Entry? entry;
        lock (_sync)
        {
            int index = IndexOf(id);
            if (index < 0) return;
            entry = _entries[index];
            _entries.RemoveAt(index);
        }

        RaiseChanged();
        if (entry is null) return;
        select(entry)?.Invoke();
    }

    private int IndexOf(string id) =>
        _entries.FindIndex(entry => string.Equals(entry.Alert.Id, id, StringComparison.Ordinal));

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private sealed record Entry(
        Alert Alert,
        AlertPlacement Placement,
        Action? OnAction,
        Action? OnSecondaryAction,
        Action? OnDismiss);
}
