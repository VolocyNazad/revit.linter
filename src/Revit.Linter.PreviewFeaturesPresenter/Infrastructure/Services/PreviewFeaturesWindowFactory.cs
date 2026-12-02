using Revit.Context.Abstractions.Services;
using Revit.Linter.Behaviors;
using Revit.Linter.PreviewFeaturesPresenter.Views;
using Revit.Linter.ThemeManaging.Abstractions.Services;
using System.Windows;

namespace Revit.Linter.PreviewFeaturesPresenter.Infrastructure.Services;

/// <summary>Creates the windows of the preview features and binds them to their view models.</summary>
/// <remarks>
/// Window creation stays on the module composition boundary, so no view model references a concrete view.
/// The shared <see cref="WindowOwner"/> mechanic keeps a window above the window the user works in.
/// </remarks>
internal sealed class PreviewFeaturesWindowFactory(IThemeService themeService, IRevitContext revitContext)
{
    /// <summary>Creates the settings window for the given view model.</summary>
    public Window CreateSettings(object dataContext)
    {
        PreviewFeaturesSettingsView window = new() { DataContext = dataContext };
        Apply(window);
        return window;
    }

    /// <summary>Creates the batch-check window for the given view model.</summary>
    public Window CreateBatchCheck(object dataContext)
    {
        BatchCheckView window = new() { DataContext = dataContext };
        Apply(window);
        return window;
    }

    private void Apply(Window window)
    {
        themeService.Register(window);
        WindowOwner.Apply(window, revitContext.UIApplication?.MainWindowHandle ?? IntPtr.Zero);
    }
}
