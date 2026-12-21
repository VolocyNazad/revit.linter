using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.BatchCheckPresenter.Infrastructure.Services;
using Revit.Linter.BatchCheckPresenter.Interactions.Abstractions;
using Revit.Linter.BatchCheckPresenter.ViewModels;
using Revit.Linter.Core.Abstractions.Services;
using System.Windows;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter.BatchCheckPresenter.Services;

/// <summary>Opens the batch-check window and keeps one instance of it.</summary>
/// <remarks>
/// The window is modeless: the batch check needs a responsive Revit between files and shows its progress.
/// A second call brings the open window forward instead of creating another one.
/// </remarks>
internal sealed class BatchCheck(
        IServiceProvider services,
        BatchCheckWindowFactory windowFactory,
        IPreviewFeaturesMode mode)
    : IBatchCheckPresenter, IDisposable
{
    private Window? _batchCheckWindow;

    /// <inheritdoc />
    public void Show()
    {
        if (!mode.IsEnabled) return;
        if (Activate(_batchCheckWindow)) return;

        BatchCheckViewModel viewModel = services.GetRequiredService<BatchCheckViewModel>();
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
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _batchCheckWindow?.Close();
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
