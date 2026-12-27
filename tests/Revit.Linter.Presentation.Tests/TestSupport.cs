using Revit.Linter.Core.Abstractions.Services;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Tests;

/// <summary>In-memory value store for the presentation tests.</summary>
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

/// <summary>Host event source that lets a test raise no events.</summary>
internal sealed class SilentRevitEventSource : IRevitEventSource
{
    private Action<RevitEventType>? _changed;
    private Action<string>? _saving;

    public event Action<RevitEventType>? Changed
    {
        add => _changed += value;
        remove => _changed -= value;
    }

    public event Action<string>? Saving
    {
        add => _saving += value;
        remove => _saving -= value;
    }
}
