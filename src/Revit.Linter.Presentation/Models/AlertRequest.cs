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
    Action? OnDismiss = null)
{
    /// <summary>Creates an alert request with the given severity and no buttons or close work.</summary>
    /// <param name="id">The stable identity used to replace or dismiss the alert.</param>
    /// <param name="placement">The pane that shows the alert.</param>
    /// <param name="severity">The visual tone of the alert.</param>
    /// <param name="title">The short heading.</param>
    /// <param name="message">The explanation under the heading.</param>
    /// <returns>The alert request.</returns>
    public static AlertRequest Create(
        string id,
        AlertPlacement placement,
        AlertSeverity severity,
        string title,
        string message) =>
        new(id, placement, severity, title, message);

    /// <summary>Creates an informational alert request.</summary>
    /// <param name="id">The stable identity used to replace or dismiss the alert.</param>
    /// <param name="placement">The pane that shows the alert.</param>
    /// <param name="title">The short heading.</param>
    /// <param name="message">The explanation under the heading.</param>
    /// <returns>The alert request.</returns>
    public static AlertRequest Info(
        string id, AlertPlacement placement, string title, string message) =>
        Create(id, placement, AlertSeverity.Info, title, message);

    /// <summary>Creates a success alert request.</summary>
    /// <param name="id">The stable identity used to replace or dismiss the alert.</param>
    /// <param name="placement">The pane that shows the alert.</param>
    /// <param name="title">The short heading.</param>
    /// <param name="message">The explanation under the heading.</param>
    /// <returns>The alert request.</returns>
    public static AlertRequest Success(
        string id, AlertPlacement placement, string title, string message) =>
        Create(id, placement, AlertSeverity.Success, title, message);

    /// <summary>Creates a warning alert request.</summary>
    /// <param name="id">The stable identity used to replace or dismiss the alert.</param>
    /// <param name="placement">The pane that shows the alert.</param>
    /// <param name="title">The short heading.</param>
    /// <param name="message">The explanation under the heading.</param>
    /// <returns>The alert request.</returns>
    public static AlertRequest Warning(
        string id, AlertPlacement placement, string title, string message) =>
        Create(id, placement, AlertSeverity.Warning, title, message);

    /// <summary>Creates an error alert request.</summary>
    /// <param name="id">The stable identity used to replace or dismiss the alert.</param>
    /// <param name="placement">The pane that shows the alert.</param>
    /// <param name="title">The short heading.</param>
    /// <param name="message">The explanation under the heading.</param>
    /// <returns>The alert request.</returns>
    public static AlertRequest Error(
        string id, AlertPlacement placement, string title, string message) =>
        Create(id, placement, AlertSeverity.Error, title, message);

    /// <summary>Returns a copy of the alert request with the given action buttons, in order.</summary>
    /// <param name="actions">The action buttons of the alert.</param>
    /// <returns>The alert request with the action buttons.</returns>
    public AlertRequest WithActions(params AlertAction[] actions) =>
        this with { Actions = actions };

    /// <summary>Returns a copy of the alert request with one more action button at the end.</summary>
    /// <param name="text">The button text.</param>
    /// <param name="work">The work the button runs; <see langword="null"/> hides the alert and keeps the state.</param>
    /// <returns>The alert request with the added action button.</returns>
    public AlertRequest WithAction(string text, Action? work = null) =>
        this with { Actions = [.. Actions ?? [], new AlertAction(text, work)] };

    /// <summary>Returns a copy of the alert request with the work the close button runs.</summary>
    /// <param name="onDismiss">The work the close button runs; the alert is removed before it runs.</param>
    /// <returns>The alert request with the close work.</returns>
    public AlertRequest WithDismiss(Action? onDismiss) =>
        this with { OnDismiss = onDismiss };

    /// <summary>Returns a copy of the alert request without the close button.</summary>
    /// <returns>The alert request that cannot be dismissed.</returns>
    public AlertRequest NotDismissible() =>
        this with { IsDismissible = false };
}
