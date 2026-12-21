using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Models;
using Toolkit.ValueStore.Abstractions;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Remembers and publishes the user's choice to use the preview features.</summary>
/// <remarks>
/// The open views listen to <see cref="Changed"/> and show or hide their preview controls: the batch-check
/// button of the pane tool bar appears only while the mode is on.
/// </remarks>
internal sealed class PreviewFeaturesMode(IValueStore<PreviewFeaturesSettings> settingsStore)
    : IPreviewFeaturesMode
{
    /// <inheritdoc />
    public bool IsEnabled => settingsStore.CurrentValue.IsEnabled;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public void SetEnabled(bool enabled)
    {
        if (enabled == IsEnabled) return;

        settingsStore.Update(state => state.IsEnabled = enabled);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
