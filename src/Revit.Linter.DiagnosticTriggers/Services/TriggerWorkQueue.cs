namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Queues work items with a key and coalesces repeated keys while they stay pending.</summary>
/// <typeparam name="T">The queued payload type.</typeparam>
internal sealed class TriggerWorkQueue<T>
{
    private readonly List<Entry> _items = [];
    private readonly HashSet<string> _keys = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the number of pending items.</summary>
    public int Count => _items.Count;

    /// <summary>Adds an item unless the same key is already pending.</summary>
    /// <param name="key">The coalescing key.</param>
    /// <param name="item">The payload.</param>
    /// <returns><see langword="true"/> when the item was added; otherwise, <see langword="false"/>.</returns>
    public bool TryEnqueue(string key, T item)
    {
        if (!_keys.Add(key)) return false;
        _items.Add(new Entry(key, item));
        return true;
    }

    /// <summary>Gets the first pending item without removing it.</summary>
    public T? Peek() => _items.Count == 0 ? default : _items[0].Item;

    /// <summary>Removes the first pending item and releases its key.</summary>
    public void CompleteFirst()
    {
        if (_items.Count == 0) return;
        Entry entry = _items[0];
        _items.RemoveAt(0);
        _keys.Remove(entry.Key);
    }

    /// <summary>Removes every pending item and releases every key.</summary>
    public void Clear()
    {
        _items.Clear();
        _keys.Clear();
    }

    private sealed record Entry(string Key, T Item);
}
