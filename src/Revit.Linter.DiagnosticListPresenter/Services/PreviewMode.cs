using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Models;
using Toolkit.ValueStore.Abstractions;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

namespace Revit.Linter.DiagnosticListPresenter.Services;

/// <summary>Remembers and publishes the user's choice to see the preview checks.</summary>
/// <remarks>
/// The catalog listens as a change source, so switching the mode refreshes the published checks: the preview
/// checks disappear from the list and stop running when the mode is off, and return when it is on.
/// </remarks>
internal sealed class PreviewMode(IValueStore<PreviewSettings> settingsStore)
    : IPreviewMode, IDiagnosticCatalogChangeSource
{
    private readonly Lock _sync = new();
    private readonly List<Action> _listeners = [];

    /// <inheritdoc />
    public bool IsEnabled => settingsStore.CurrentValue.IsEnabled;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public void SetEnabled(bool enabled)
    {
        if (enabled == IsEnabled) return;

        settingsStore.Update(state => state.IsEnabled = enabled);
        RaiseChanged();
        NotifyListeners();
    }

    /// <inheritdoc />
    public IDisposable OnChange(Action listener)
    {
        if (listener is null) throw new ArgumentNullException(nameof(listener));

        lock (_sync)
            _listeners.Add(listener);
        return new Subscription(this, listener);
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private void NotifyListeners()
    {
        Action[] listeners;
        lock (_sync)
            listeners = [.. _listeners];
        foreach (Action listener in listeners) listener();
    }

    private void Unsubscribe(Action listener)
    {
        lock (_sync)
            _listeners.Remove(listener);
    }

    private sealed class Subscription(PreviewMode owner, Action listener) : IDisposable
    {
        private PreviewMode? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Unsubscribe(listener);
    }
}
