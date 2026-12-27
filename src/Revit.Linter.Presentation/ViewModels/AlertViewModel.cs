using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IDotUnderstand;
using Revit.Linter.Presentation.Models;
using System.Globalization;
using System.Windows.Input;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>Shows one inline alert in a pane and runs the work of its buttons.</summary>
[GenerateLocalizedProperties]
public sealed partial class AlertViewModel : ObservableObject
{
    private const int MaxVisibleCauses = 3;
    private const string ListItemMarker = "\u2022 ";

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

        IReadOnlyList<string> lines = SplitLines(alert.Message);
        int visibleLineCount = Math.Min(lines.Count, 1 + MaxVisibleCauses);
        VisibleMessage = lines.Count == 0
            ? alert.Message
            : string.Join(Environment.NewLine, lines.Take(visibleLineCount));
        LeadMessage = lines.Count == 0 ? alert.Message : lines[0];
        VisibleListMessage = string.Join(
            Environment.NewLine,
            lines.Skip(1).Take(MaxVisibleCauses));
        HasListMessage = !string.IsNullOrWhiteSpace(VisibleListMessage);
        int hiddenLineCount = Math.Max(0, lines.Count - visibleLineCount);
        HasHiddenLines = hiddenLineCount > 0;
        ExpanderText = HasHiddenLines ? "+" + hiddenLineCount.ToString(CultureInfo.InvariantCulture) : string.Empty;
        ExpandedMessage = HasHiddenLines
            ? string.Join(
                Environment.NewLine,
                lines.Skip(1).Select(static line => ListItemMarker + line))
            : string.Empty;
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

    /// <summary>Gets the complete explanation under the heading.</summary>
    public string Message { get; }

    /// <summary>Gets the visible part of the explanation, limited to the lead line and three causes.</summary>
    public string VisibleMessage { get; }

    /// <summary>Gets the lead line that introduces the alert list.</summary>
    public string LeadMessage { get; }

    /// <summary>Gets the visible list lines shown in the body as the prominent part of the alert.</summary>
    public string VisibleListMessage { get; }

    /// <summary>Gets whether the alert shows a list under its lead line.</summary>
    public bool HasListMessage { get; }

    /// <summary>Gets the complete cause list with a bullet marker on each line for the popup.</summary>
    public string ExpandedMessage { get; }

    /// <summary>Gets the label of the expander that opens the folded causes.</summary>
    public string ExpanderText { get; }

    /// <summary>Gets whether the alert folds some of its cause lines behind the expander.</summary>
    public bool HasHiddenLines { get; }

    /// <summary>Gets whether the alert shows the explanation.</summary>
    public bool HasMessage => !string.IsNullOrWhiteSpace(Message);

    /// <summary>Gets or sets whether the popup with all causes is open.</summary>
    [ObservableProperty]
    private bool _isListExpanded;

    /// <summary>Gets the queue position shown in the corner, or <see langword="null"/> when the alert is alone.</summary>
    public string? CounterText { get; }

    /// <summary>Gets whether the alert shows the queue navigation controls.</summary>
    public bool HasNavigation => CounterText is not null;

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

    /// <summary>Opens the popup with all causes of the alert.</summary>
    [RelayCommand]
    private void ExpandList()
    {
        IsListExpanded = false;
        IsListExpanded = true;
    }

    /// <summary>Marks the expanded causes popup as closed.</summary>
    [RelayCommand]
    private void CollapseList() => IsListExpanded = false;

    private static List<string> SplitLines(string message)
    {
        List<string> lines = [];
        foreach (string rawLine in message.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            string line = rawLine.TrimEnd();
            if (!string.IsNullOrWhiteSpace(line)) lines.Add(line);
        }
        return lines;
    }
}

/// <summary>Shows one action button of an inline alert.</summary>
public sealed class AlertActionViewModel(string text, ICommand command)
{
    /// <summary>Gets the text of the button.</summary>
    public string Text { get; } = text;

    /// <summary>Gets the command of the button.</summary>
    public ICommand Command { get; } = command;
}
