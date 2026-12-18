using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Tests;

/// <summary>In-memory value store for the presentation state tests.</summary>
/// <typeparam name="TSettings">The settings type the store keeps.</typeparam>
internal sealed class TestValueStore<TSettings> : IValueStore<TSettings>
    where TSettings : class, new()
{
    private readonly List<Action<TSettings>> _listeners = [];

    public TSettings CurrentValue { get; set; } = new();

    public int UpdateCount { get; private set; }

    public IDisposable OnChange(Action<TSettings> listener)
    {
        _listeners.Add(listener);
        return new Subscription(_listeners, listener);
    }

    public void Update(Action<TSettings> change)
    {
        UpdateCount++;
        change(CurrentValue);
        foreach (Action<TSettings> listener in _listeners) listener(CurrentValue);
    }

    private sealed class Subscription(
        List<Action<TSettings>> listeners,
        Action<TSettings> listener) : IDisposable
    {
        public void Dispose() => listeners.Remove(listener);
    }
}
