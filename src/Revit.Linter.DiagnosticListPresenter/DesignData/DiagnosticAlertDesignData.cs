#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Presentation.Models;
using System.Windows.Input;

namespace Revit.Linter.DiagnosticListPresenter.DesignData;

/// <summary>Provides a representative inline alert of <see cref="Views.DiagnosticListView"/>.</summary>
/// <remarks>
/// The alert template binds to these members. The runtime type is <see cref="Presentation.ViewModels.AlertViewModel"/>;
/// this class repeats the same member names so the XAML designer resolves every binding without services.
/// </remarks>
internal sealed class DiagnosticAlertDesignData(
    AlertSeverity severity,
    string title,
    string message,
    string actionText,
    string secondaryActionText)
{
    /// <summary>Gets the visual tone of the alert.</summary>
    public AlertSeverity Severity { get; } = severity;

    /// <summary>Gets the short heading.</summary>
    public string Title { get; } = title;

    /// <summary>Gets the explanation under the heading.</summary>
    public string Message { get; } = message;

    /// <summary>Gets the text of the action button.</summary>
    public string ActionText { get; } = actionText;

    /// <summary>Gets whether the alert shows the action button.</summary>
    public bool HasAction => !string.IsNullOrWhiteSpace(ActionText);

    /// <summary>Gets the text of the secondary button.</summary>
    public string SecondaryActionText { get; } = secondaryActionText;

    /// <summary>Gets whether the alert shows the secondary button.</summary>
    public bool HasSecondaryAction => !string.IsNullOrWhiteSpace(SecondaryActionText);

    /// <summary>Gets whether the alert shows the explanation.</summary>
    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    /// <summary>Gets whether the alert shows the close button.</summary>
    public bool IsDismissible => true;

    /// <summary>Gets the command of the action button.</summary>
    public ICommand ActionCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command of the secondary button.</summary>
    public ICommand SecondaryActionCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command of the close button.</summary>
    public ICommand DismissCommand { get; } = new RelayCommand(() => { });
}
