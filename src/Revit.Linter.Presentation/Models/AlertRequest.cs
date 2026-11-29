namespace Revit.Linter.Presentation.Models;

/// <summary>Describes an inline alert and what its buttons do.</summary>
/// <param name="Id">The stable identity used to replace or dismiss the alert.</param>
/// <param name="Placement">The pane that shows the alert.</param>
/// <param name="Severity">The visual tone of the alert.</param>
/// <param name="Title">The short heading.</param>
/// <param name="Message">The explanation under the heading.</param>
/// <param name="ActionText">The text of the action button, or <see langword="null"/> when the alert has no action.</param>
/// <param name="IsDismissible">Whether the alert shows the close button.</param>
/// <param name="SecondaryActionText">The text of the secondary button, or <see langword="null"/> when the alert has none.</param>
/// <param name="OnAction">The work the action button runs; the alert is removed before it runs.</param>
/// <param name="OnDismiss">The work the close button runs; the alert is removed before it runs.</param>
/// <param name="OnSecondaryAction">The work the secondary button runs; the alert is removed before it runs.</param>
public sealed record AlertRequest(
    string Id,
    AlertPlacement Placement,
    AlertSeverity Severity,
    string Title,
    string Message,
    string? ActionText = null,
    bool IsDismissible = true,
    string? SecondaryActionText = null,
    Action? OnAction = null,
    Action? OnDismiss = null,
    Action? OnSecondaryAction = null);
