using Revit.Linter.Presentation.Models;

namespace Revit.Linter.Presentation.Abstractions.Services;

/// <summary>Holds the inline alerts that the panes of the add-in show.</summary>
/// <remarks>
/// An alert is shown inside a page, not in a dialog. The caller states the pane that shows it, so a module
/// raises the alert it owns without knowing how the pane draws it. A caller that must not raise a duplicate
/// uses the same <see cref="AlertRequest.Id"/>; the newer request replaces the older alert with that identity.
/// </remarks>
public interface IAlertService
{
    /// <summary>Raised after an alert is shown, replaced, dismissed or run.</summary>
    event EventHandler? Changed;

    /// <summary>Gets the alerts of one pane in the order they were shown.</summary>
    /// <param name="placement">The pane whose alerts are requested.</param>
    /// <returns>The alerts of the pane; empty when the pane has none.</returns>
    IReadOnlyList<Alert> GetAlerts(AlertPlacement placement);

    /// <summary>Shows an alert, replacing an alert with the same identity.</summary>
    /// <param name="request">The alert and the work its buttons run.</param>
    /// <exception cref="T:System.ArgumentException">The identity or the title is missing.</exception>
    void Show(AlertRequest request);

    /// <summary>Removes an alert and runs the work of its close button.</summary>
    /// <param name="id">The identity of the alert.</param>
    void Dismiss(string id);

    /// <summary>Removes an alert and runs the work of its action button.</summary>
    /// <param name="id">The identity of the alert.</param>
    void InvokeAction(string id);

    /// <summary>Removes an alert and runs the work of its secondary button.</summary>
    /// <param name="id">The identity of the alert.</param>
    void InvokeSecondaryAction(string id);
}
