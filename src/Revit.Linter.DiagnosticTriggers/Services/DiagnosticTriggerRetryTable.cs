namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Stores pending snooze retries and releases them only while triggers are enabled.</summary>
/// <typeparam name="T">The payload of a pending retry.</typeparam>
internal sealed class DiagnosticTriggerRetryTable<T>
{
    private readonly List<Entry> _entries = [];

    /// <summary>Gets whether retries are accepted and returned.</summary>
    public bool IsEnabled { get; private set; }

    /// <summary>Turns the table on or off; turning it off drops every pending retry.</summary>
    /// <param name="enabled">Whether triggers are enabled.</param>
    public void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
        if (!enabled) _entries.Clear();
    }

    /// <summary>Adds or updates the retry of one key.</summary>
    /// <param name="key">The coalescing key.</param>
    /// <param name="payload">The payload to return when the retry becomes due.</param>
    /// <param name="dueAt">The moment the retry becomes due.</param>
    /// <returns><see langword="true"/> when the retry was stored; <see langword="false"/> when retries are disabled.</returns>
    public bool Schedule(string key, T payload, DateTimeOffset dueAt)
    {
        if (!IsEnabled) return false;

        Entry? existing = _entries.FirstOrDefault(entry =>
            string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
            _entries.Add(new Entry(key, payload, dueAt));
        else
        {
            existing.Payload = payload;
            existing.DueAt = dueAt;
        }

        return true;
    }

    /// <summary>Determines whether the key has a pending retry.</summary>
    /// <param name="key">The coalescing key.</param>
    public bool HasPending(string key) =>
        _entries.Any(entry => string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>Removes the retry of one key.</summary>
    /// <param name="key">The coalescing key.</param>
    public void Cancel(string key) =>
        _entries.RemoveAll(entry => string.Equals(entry.Key, key, StringComparison.OrdinalIgnoreCase));

    /// <summary>Removes and returns the payloads of the retries due at the current moment.</summary>
    /// <param name="now">The current local moment.</param>
    public IReadOnlyList<T> TakeDue(DateTimeOffset now)
    {
        if (!IsEnabled) return [];

        List<Entry> due = [.. _entries.Where(entry => entry.DueAt <= now)];
        foreach (Entry entry in due) _entries.Remove(entry);
        return [.. due.Select(entry => entry.Payload)];
    }

    /// <summary>Gets the earliest due time of the pending retries, or <see langword="null"/> when none is pending or retries are off.</summary>
    public DateTimeOffset? NextDue =>
        IsEnabled
            ? _entries.Select(entry => (DateTimeOffset?)entry.DueAt).Min()
            : null;

    /// <summary>Removes pending retries whose payload is no longer accepted.</summary>
    /// <param name="predicate">Determines whether a pending retry is kept.</param>
    public void Retain(Func<T, bool> predicate) =>
        _entries.RemoveAll(entry => !predicate(entry.Payload));

    /// <summary>Removes every pending retry without changing the enabled state.</summary>
    public void Clear() => _entries.Clear();

    private sealed class Entry(string key, T payload, DateTimeOffset dueAt)
    {
        public string Key { get; } = key;
        public T Payload { get; set; } = payload;
        public DateTimeOffset DueAt { get; set; } = dueAt;
    }
}
