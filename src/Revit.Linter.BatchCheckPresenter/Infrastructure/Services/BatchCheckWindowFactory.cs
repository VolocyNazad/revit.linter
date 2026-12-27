using Revit.Context.Abstractions.Services;
using Revit.Linter.BatchCheckPresenter.Views;
using Revit.Linter.Behaviors;
using Revit.Linter.ThemeManaging.Abstractions.Services;
using System.Windows;

namespace Revit.Linter.BatchCheckPresenter.Infrastructure.Services;

/// <summary>Creates the batch-check window and binds it to its view model.</summary>
/// <remarks>
/// Window creation stays on the module composition boundary, so no view model references a concrete view.
/// The shared <see cref="WindowOwner"/> mechanic keeps a window above the window the user works in.
/// </remarks>
internal sealed class BatchCheckWindowFactory(IThemeService themeService, IRevitUiContext revitContext)
{
    /// <summary>Creates the batch-check window for the given view model.</summary>
    public Window CreateBatchCheck(object dataContext)
    {
        BatchCheckView window = new() { DataContext = dataContext };
        themeService.Register(window);
        WindowOwner.Apply(window, revitContext.UIApplication?.MainWindowHandle ?? IntPtr.Zero);
        return window;
    }
}
