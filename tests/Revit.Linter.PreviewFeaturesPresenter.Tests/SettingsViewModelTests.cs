using Revit.Linter.Presentation.Models;
using Revit.Linter.PreviewFeaturesPresenter.ViewModels;
using Revit.Linter.Testing;

namespace Revit.Linter.PreviewFeaturesPresenter.Tests;

/// <summary>Covers the settings window model: the stored choices and the reset to their defaults.</summary>
public sealed class SettingsViewModelTests
{
    [Fact]
    public void Reset_restores_the_default_values()
    {
        var mode = new FakePreviewFeaturesMode(isEnabled: true);
        var settings = new TestReportExportSettingsStore(
            new ReportExportSettings { OpenAfterExport = false });
        using var viewModel = new SettingsViewModel(mode, settings);

        viewModel.ResetCommand.Execute(null);

        Assert.False(viewModel.IsEnabled);
        Assert.True(viewModel.OpenAfterExport);
        Assert.False(mode.IsEnabled);
        Assert.True(settings.CurrentValue.OpenAfterExport);
    }

    [Fact]
    public void The_open_after_export_choice_is_stored()
    {
        var settings = new TestReportExportSettingsStore(
            new ReportExportSettings { OpenAfterExport = true });
        using var viewModel = new SettingsViewModel(new FakePreviewFeaturesMode(false), settings);

        viewModel.OpenAfterExport = false;

        Assert.False(settings.CurrentValue.OpenAfterExport);
    }
}
