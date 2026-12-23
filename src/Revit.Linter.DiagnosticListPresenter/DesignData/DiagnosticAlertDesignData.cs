#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Localization;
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
    IReadOnlyList<string> actionTexts,
    string? counterText = null)
{
    /// <summary>Gets the visual tone of the alert.</summary>
    public AlertSeverity Severity { get; } = severity;

    /// <summary>Gets the short heading.</summary>
    public string Title { get; } = title;

    /// <summary>Gets the explanation under the heading.</summary>
    public string Message { get; } = message;

    /// <summary>Gets whether the alert shows the explanation.</summary>
    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    /// <summary>Gets the queue position shown in the corner, or <see langword="null"/> when the alert is alone.</summary>
    public string? CounterText { get; } = counterText;

    /// <summary>Gets whether the alert shows the queue navigation controls.</summary>
    public bool HasNavigation => CounterText is not null;

    /// <summary>Gets the tooltip of the previous-alert button.</summary>
    public string PreviousToolTip =>
        LocalizationResourceReader.GetString("Revit.Linter.Localization.Presentation.ViewModels.AlertViewModel", "previous_toolTip");

    /// <summary>Gets the tooltip of the next-alert button.</summary>
    public string NextToolTip =>
        LocalizationResourceReader.GetString("Revit.Linter.Localization.Presentation.ViewModels.AlertViewModel", "next_toolTip");

    /// <summary>Gets whether the alert shows the close button.</summary>
    public bool IsDismissible => true;

    /// <summary>Gets the action buttons in order.</summary>
    public IReadOnlyList<DiagnosticAlertActionDesignData> Actions { get; } =
        actionTexts.Select(text => new DiagnosticAlertActionDesignData(text)).ToArray();

    /// <summary>Gets the command of the close button.</summary>
    public ICommand DismissCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that shows the previous alert in the queue.</summary>
    public ICommand PreviousCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that shows the next alert in the queue.</summary>
    public ICommand NextCommand { get; } = new RelayCommand(() => { });
}

/// <summary>Provides a representative action button of an inline alert.</summary>
internal sealed class DiagnosticAlertActionDesignData(string text)
{
    /// <summary>Gets the text of the button.</summary>
    public string Text { get; } = text;

    /// <summary>Gets the command of the button.</summary>
    public ICommand Command { get; } = new RelayCommand(() => { });
}
