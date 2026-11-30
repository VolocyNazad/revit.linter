namespace Revit.Linter.Presentation.Models;

/// <summary>Describes one inline alert as a pane shows it.</summary>
/// <param name="Id">The stable identity used to replace or dismiss the alert.</param>
/// <param name="Severity">The visual tone of the alert.</param>
/// <param name="Title">The short heading.</param>
/// <param name="Message">The explanation under the heading.</param>
/// <param name="Actions">The texts of the action buttons in order; empty when the alert has none.</param>
/// <param name="IsDismissible">Whether the alert shows the close button.</param>
public sealed record Alert(
    string Id,
    AlertSeverity Severity,
    string Title,
    string Message,
    IReadOnlyList<string> Actions,
    bool IsDismissible);
