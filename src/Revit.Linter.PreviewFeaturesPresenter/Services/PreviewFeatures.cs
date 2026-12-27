using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.BatchCheckPresenter.Interactions.Abstractions;
using Revit.Linter.PreviewFeaturesPresenter.Infrastructure.Services;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;
using Revit.Linter.PreviewFeaturesPresenter.ViewModels;
using System.Windows;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Opens the settings window and the windows of the experimental features.</summary>
/// <remarks>
/// The settings window is modeless: it explains the experimental features while the user looks at the panes.
/// A second call brings the open window forward instead of creating another one; the batch-check window is
/// owned by its own presenter.
/// </remarks>
internal sealed class PreviewFeatures(
        IServiceProvider services,
        PreviewFeaturesWindowFactory windowFactory,
        IBatchCheckPresenter batchCheck)
    : IPreviewFeatures, IDisposable
{
    private Window? _settingsWindow;

    /// <inheritdoc />
    public void ShowSettings()
    {
        if (Activate(_settingsWindow)) return;

        SettingsViewModel viewModel = services.GetRequiredService<SettingsViewModel>();
        Window window = windowFactory.CreateSettings(viewModel);
        _settingsWindow = window;
        viewModel.CloseRequested += (_, _) => window.Close();
        window.Closed += (_, _) =>
        {
            _settingsWindow = null;
            viewModel.Dispose();
        };
        window.Show();
    }

    /// <inheritdoc />
    public void ShowBatchCheck() => batchCheck.Show();

    /// <inheritdoc />
    public void Dispose()
    {
        _settingsWindow?.Close();
        _settingsWindow = null;
    }

    private static bool Activate(Window? window)
    {
        if (window is not { IsVisible: true }) return false;

        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
        return true;
    }
}
