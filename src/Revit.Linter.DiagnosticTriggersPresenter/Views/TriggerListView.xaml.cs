using Revit.Linter.ThemeManaging.Abstractions.Services;

namespace Revit.Linter.DiagnosticTriggersPresenter.Views;

/// <summary>Displays the configured diagnostic triggers and their active state.</summary>
public sealed partial class TriggerListView
{
    /// <summary>Initializes the trigger-list view and registers it for application theme updates.</summary>
    /// <param name="themeService">Applies the current application theme to the view.</param>
    public TriggerListView(IThemeService themeService)
    {
        InitializeComponent();
        themeService.Register(this);
    }

    /// <summary>Initializes the view for the XAML designer, which has no application services.</summary>
    public TriggerListView() => InitializeComponent();
}
