using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Infrastructure.Services;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;
using Revit.Linter.PreviewFeaturesPresenter.ViewModels;
using System.Windows;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Opens the settings window and the batch-check window and keeps one instance of each.</summary>
/// <remarks>
/// Both windows are modeless: the batch check needs a responsive Revit between files and shows its progress,
/// and the settings window explains the experimental features while the user looks at the panes. A second
/// call brings the open window forward instead of creating another one.
/// </remarks>
internal sealed class PreviewFeatures(
        IServiceProvider services,
        PreviewFeaturesWindowFactory windowFactory,
        IPreviewFeaturesMode mode)
    : IPreviewFeatures, IDisposable
{
    private Window? _settingsWindow;
    private Window? _batchCheckWindow;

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
    public void ShowBatchCheck()
    {
        if (!mode.IsEnabled) return;
        if (Activate(_batchCheckWindow)) return;

        BatchCheckViewModel viewModel = services.GetRequiredService<BatchCheckViewModel>();
        if (!viewModel.SelectFiles())
        {
            viewModel.Dispose();
            return;
        }

        Window window = windowFactory.CreateBatchCheck(viewModel);
        _batchCheckWindow = window;
        viewModel.CloseRequested += (_, _) => window.Close();
        window.Closed += (_, _) =>
        {
            _batchCheckWindow = null;
            viewModel.Dispose();
        };
        window.Show();
        window.Activate();
        _ = viewModel.RunAsync();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _settingsWindow?.Close();
        _batchCheckWindow?.Close();
        _settingsWindow = null;
        _batchCheckWindow = null;
    }

    private static bool Activate(Window? window)
    {
        if (window is not { IsVisible: true }) return false;

        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
        window.Activate();
        return true;
    }
}
