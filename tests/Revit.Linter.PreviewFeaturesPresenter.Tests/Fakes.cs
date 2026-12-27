using Revit.Linter.PreviewFeaturesPresenter.Models;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.PreviewFeaturesPresenter.Tests;

/// <summary>Stands in for the persisted preview-feature setting.</summary>
internal sealed class TestStore : IValueStore<PreviewFeaturesSettings>
{
    public PreviewFeaturesSettings CurrentValue { get; set; } = new();

    public IDisposable OnChange(Action<PreviewFeaturesSettings> listener) => new NoSubscription();

    public void Update(Action<PreviewFeaturesSettings> change) => change(CurrentValue);

    private sealed class NoSubscription : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
