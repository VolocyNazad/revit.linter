namespace Revit.Linter.Presentation.Models;

/// <summary>Describes one inline alert as a pane shows it.</summary>
/// <param name="Id">The stable identity used to replace or dismiss the alert.</param>
/// <param name="Severity">The visual tone of the alert.</param>
/// <param name="Title">The short heading.</param>
/// <param name="Message">The explanation under the heading.</param>
/// <param name="ActionText">The text of the action button, or <see langword="null"/> when the alert has no action.</param>
/// <param name="IsDismissible">Whether the alert shows the close button.</param>
/// <param name="SecondaryActionText">The text of the secondary button, or <see langword="null"/> when the alert has none.</param>
public sealed record Alert(
    string Id,
    AlertSeverity Severity,
    string Title,
    string Message,
    string? ActionText,
    bool IsDismissible,
    string? SecondaryActionText = null);
