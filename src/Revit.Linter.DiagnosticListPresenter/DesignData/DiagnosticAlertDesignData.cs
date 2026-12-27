#pragma warning disable S2325 // The XAML designer binds to instance members only, so design properties stay non-static.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.Presentation.Models;
using System.Windows.Input;
using Revit.Linter.Presentation.ViewModels;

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

    /// <summary>Gets the complete explanation under the heading.</summary>
    public string Message { get; } = message;

    /// <summary>Gets the visible part of the explanation.</summary>
    public string VisibleMessage { get; } = message;

    /// <summary>Gets the lead line that introduces the alert list.</summary>
    public string LeadMessage { get; } = SplitMessage(message).Lead;

    /// <summary>Gets the visible list lines shown in the body of the alert.</summary>
    public string VisibleListMessage { get; } = SplitMessage(message).List;

    /// <summary>Gets whether the alert shows a list under its lead line.</summary>
    public bool HasListMessage => !string.IsNullOrWhiteSpace(VisibleListMessage);

    /// <summary>Gets the complete cause list shown in the popup.</summary>
    public string ExpandedMessage { get; } = message;

    /// <summary>Gets the label of the expander that opens the folded causes.</summary>
    public string ExpanderText { get; } = string.Empty;

    /// <summary>Gets whether the alert folds some of its cause lines behind the expander.</summary>
    public bool HasHiddenLines => false;

    /// <summary>Gets whether the alert shows the explanation.</summary>
    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    /// <summary>Gets the localized tooltip of the expander that opens the folded causes.</summary>
    public string ExpandListToolTip => AlertViewModel.Strings.ExpandListToolTip;

    /// <summary>Gets or sets whether the popup with all causes is open.</summary>
    public bool IsListExpanded { get; set; }

    /// <summary>Gets the command that opens the popup with all causes.</summary>
    public ICommand ExpandListCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the command that marks the expanded causes popup as closed.</summary>
    public ICommand CollapseListCommand { get; } = new RelayCommand(() => { });

    /// <summary>Gets the queue position shown in the corner, or <see langword="null"/> when the alert is alone.</summary>
    public string? CounterText { get; } = counterText;

    /// <summary>Gets whether the alert shows the queue navigation controls.</summary>
    public bool HasNavigation => CounterText is not null;

    /// <summary>Gets the tooltip of the previous-alert button.</summary>
    public string PreviousToolTip =>
        AlertViewModel.Strings.PreviousToolTip;

    /// <summary>Gets the tooltip of the next-alert button.</summary>
    public string NextToolTip =>
        AlertViewModel.Strings.NextToolTip;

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

    private static (string Lead, string List) SplitMessage(string message)
    {
        string[] lines = message
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(static line => line.TrimEnd())
            .Where(static line => !string.IsNullOrWhiteSpace(line))
            .ToArray();
        return lines.Length == 0
            ? (message, string.Empty)
            : (lines[0], string.Join(Environment.NewLine, lines.Skip(1)));
    }
}

/// <summary>Provides a representative action button of an inline alert.</summary>
internal sealed class DiagnosticAlertActionDesignData(string text)
{
    /// <summary>Gets the text of the button.</summary>
    public string Text { get; } = text;

    /// <summary>Gets the command of the button.</summary>
    public ICommand Command { get; } = new RelayCommand(() => { });
}
