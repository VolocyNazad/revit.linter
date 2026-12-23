using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.Models;
using System.Windows.Input;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>Shows one inline alert in a pane and runs the work of its buttons.</summary>
public sealed class AlertViewModel
{
    private const string ResourceBaseName = "Revit.Linter.Localization.Presentation.ViewModels.AlertViewModel";

    /// <summary>Creates the row of one alert.</summary>
    /// <param name="alert">The alert to show.</param>
    /// <param name="dismiss">The work of the close button.</param>
    /// <param name="runAction">The work of the action button at the given position, or <see langword="null"/> when the alert has no actions.</param>
    /// <param name="counterText">The queue position shown in the corner, or <see langword="null"/> when the alert is alone.</param>
    /// <param name="previous">The work that shows the previous alert, or <see langword="null"/> when this is the first alert.</param>
    /// <param name="next">The work that shows the next alert, or <see langword="null"/> when this is the last alert.</param>
    public AlertViewModel(
        Alert alert,
        Action dismiss,
        Action<int>? runAction = null,
        string? counterText = null,
        Action? previous = null,
        Action? next = null)
    {
        if (alert is null) throw new ArgumentNullException(nameof(alert));
        if (dismiss is null) throw new ArgumentNullException(nameof(dismiss));

        Severity = alert.Severity;
        Title = alert.Title;
        Message = alert.Message;
        CounterText = counterText;
        IsDismissible = alert.IsDismissible;
        DismissCommand = new RelayCommand(dismiss);
        PreviousCommand = new RelayCommand(previous ?? (() => { }), () => previous is not null);
        NextCommand = new RelayCommand(next ?? (() => { }), () => next is not null);
        Actions = alert.Actions
            .Select((text, index) => new AlertActionViewModel(
                text,
                new RelayCommand(() => runAction?.Invoke(index))))
            .ToArray();
    }

    /// <summary>Gets the visual tone of the alert.</summary>
    public AlertSeverity Severity { get; }

    /// <summary>Gets the short heading.</summary>
    public string Title { get; }

    /// <summary>Gets the explanation under the heading.</summary>
    public string Message { get; }

    /// <summary>Gets whether the alert shows the explanation.</summary>
    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    /// <summary>Gets the queue position shown in the corner, or <see langword="null"/> when the alert is alone.</summary>
    public string? CounterText { get; }

    /// <summary>Gets whether the alert shows the queue navigation controls.</summary>
    public bool HasNavigation => CounterText is not null;

    /// <summary>Gets the tooltip of the previous-alert button.</summary>
    public string PreviousToolTip { get; } = LocalizationResourceReader.GetString(ResourceBaseName, "previous_toolTip");

    /// <summary>Gets the tooltip of the next-alert button.</summary>
    public string NextToolTip { get; } = LocalizationResourceReader.GetString(ResourceBaseName, "next_toolTip");

    /// <summary>Gets whether the alert shows the close button.</summary>
    public bool IsDismissible { get; }

    /// <summary>Gets the action buttons in order.</summary>
    public IReadOnlyList<AlertActionViewModel> Actions { get; }

    /// <summary>Gets whether the alert shows action buttons.</summary>
    public bool HasActions => Actions.Count > 0;

    /// <summary>Gets the command of the close button.</summary>
    public ICommand DismissCommand { get; }

    /// <summary>Gets the command that shows the previous alert in the queue.</summary>
    public ICommand PreviousCommand { get; }

    /// <summary>Gets the command that shows the next alert in the queue.</summary>
    public ICommand NextCommand { get; }
}

/// <summary>Shows one action button of an inline alert.</summary>
public sealed class AlertActionViewModel(string text, ICommand command)
{
    /// <summary>Gets the text of the button.</summary>
    public string Text { get; } = text;

    /// <summary>Gets the command of the button.</summary>
    public ICommand Command { get; } = command;
}
