namespace Revit.Linter.Presentation.Models;

/// <summary>Describes an inline alert, its buttons and what they do.</summary>
/// <param name="Id">The stable identity used to replace or dismiss the alert.</param>
/// <param name="Placement">The pane that shows the alert.</param>
/// <param name="Severity">The visual tone of the alert.</param>
/// <param name="Title">The short heading.</param>
/// <param name="Message">The explanation under the heading.</param>
/// <param name="Actions">The buttons in order; empty when the alert has none.</param>
/// <param name="IsDismissible">Whether the alert shows the close button.</param>
/// <param name="OnDismiss">The work the close button runs; the alert is removed before it runs.</param>
public sealed record AlertRequest(
    string Id,
    AlertPlacement Placement,
    AlertSeverity Severity,
    string Title,
    string Message,
    IReadOnlyList<AlertAction>? Actions = null,
    bool IsDismissible = true,
    Action? OnDismiss = null);
