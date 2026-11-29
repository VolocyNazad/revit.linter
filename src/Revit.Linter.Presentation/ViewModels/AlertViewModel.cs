using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Presentation.Models;
using System.Windows.Input;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>Shows one inline alert in a pane and runs the work of its buttons.</summary>
public sealed class AlertViewModel
{
    /// <summary>Creates the row of one alert.</summary>
    /// <param name="alert">The alert to show.</param>
    /// <param name="dismiss">The work of the close button.</param>
    /// <param name="action">The work of the action button, or <see langword="null"/> when the alert has none.</param>
    /// <param name="secondaryAction">The work of the secondary button, or <see langword="null"/> when the alert has none.</param>
    public AlertViewModel(Alert alert, Action dismiss, Action? action = null, Action? secondaryAction = null)
    {
        if (alert is null) throw new ArgumentNullException(nameof(alert));
        if (dismiss is null) throw new ArgumentNullException(nameof(dismiss));

        Severity = alert.Severity;
        Title = alert.Title;
        Message = alert.Message;
        ActionText = alert.ActionText;
        SecondaryActionText = alert.SecondaryActionText;
        IsDismissible = alert.IsDismissible;
        DismissCommand = new RelayCommand(dismiss);
        ActionCommand = new RelayCommand(() => action?.Invoke());
        SecondaryActionCommand = new RelayCommand(() => secondaryAction?.Invoke());
    }

    /// <summary>Gets the visual tone of the alert.</summary>
    public AlertSeverity Severity { get; }

    /// <summary>Gets the short heading.</summary>
    public string Title { get; }

    /// <summary>Gets the explanation under the heading.</summary>
    public string Message { get; }

    /// <summary>Gets whether the alert shows the explanation.</summary>
    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    /// <summary>Gets the text of the action button, or <see langword="null"/> when the alert has no action.</summary>
    public string? ActionText { get; }

    /// <summary>Gets whether the alert shows the action button.</summary>
    public bool HasAction => !string.IsNullOrWhiteSpace(ActionText);

    /// <summary>Gets the text of the secondary button, or <see langword="null"/> when the alert has none.</summary>
    public string? SecondaryActionText { get; }

    /// <summary>Gets whether the alert shows the secondary button.</summary>
    public bool HasSecondaryAction => !string.IsNullOrWhiteSpace(SecondaryActionText);

    /// <summary>Gets whether the alert shows the close button.</summary>
    public bool IsDismissible { get; }

    /// <summary>Gets the command of the close button.</summary>
    public ICommand DismissCommand { get; }

    /// <summary>Gets the command of the action button.</summary>
    public ICommand ActionCommand { get; }

    /// <summary>Gets the command of the secondary button.</summary>
    public ICommand SecondaryActionCommand { get; }
}
