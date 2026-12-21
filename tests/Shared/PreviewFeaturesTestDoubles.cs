using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Toolkit.ValueStore.Abstractions;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter.Testing;

/// <summary>Stands in for the stored report-export settings.</summary>
internal sealed class TestReportExportSettingsStore(ReportExportSettings? settings = null)
    : IValueStore<ReportExportSettings>
{
    public ReportExportSettings CurrentValue { get; } = settings ?? new ReportExportSettings();

    public IDisposable OnChange(Action<ReportExportSettings> listener) => new NoSubscription();

    public void Update(Action<ReportExportSettings> change) => change(CurrentValue);

    private sealed class NoSubscription : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

/// <summary>Stands in for the preview-feature mode with an explicit state.</summary>
internal sealed class FakePreviewFeaturesMode(bool isEnabled) : IPreviewFeaturesMode
{
    public bool IsEnabled { get; private set; } = isEnabled;

    public event EventHandler? Changed;

    public void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
