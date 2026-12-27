using Revit.Context.Abstractions.Services;
using Revit.Linter.Behaviors;
using Revit.Linter.PreviewFeaturesPresenter.Views;
using Revit.Linter.ThemeManaging.Abstractions.Services;
using System.Windows;

namespace Revit.Linter.PreviewFeaturesPresenter.Infrastructure.Services;

/// <summary>Creates the settings window of the preview features and binds it to its view model.</summary>
/// <remarks>
/// Window creation stays on the module composition boundary, so no view model references a concrete view.
/// The shared <see cref="WindowOwner"/> mechanic keeps a window above the window the user works in.
/// </remarks>
internal sealed class PreviewFeaturesWindowFactory(IThemeService themeService, IRevitUiContext revitContext)
{
    /// <summary>Creates the settings window for the given view model.</summary>
    public Window CreateSettings(object dataContext)
    {
        SettingsView window = new() { DataContext = dataContext };
        themeService.Register(window);
        WindowOwner.Apply(window, revitContext.UIApplication?.MainWindowHandle ?? IntPtr.Zero);
        return window;
    }
}
