namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>
/// Publishes the Revit application events that interaction view models react to.
/// </summary>
/// <remarks>
/// The add-in host owns the single Revit subscription that raises the event and does so on the Revit
/// thread. Consumers only add and remove handlers; they never subscribe to Revit events themselves,
/// so one event reaches every view model in one place and a view model can be tested without Revit.
/// </remarks>
public interface IRevitEventSource
{
    /// <summary>Occurs when Revit raises one of the observed application events.</summary>
    event Action<RevitEventType>? Changed;

    /// <summary>Occurs when Revit is about to save or synchronize a document.</summary>
    /// <remarks>
    /// The argument is the title of the document being saved. The event is separate from
    /// <see cref="Changed"/> so that a view model can restore document-bound state before the
    /// save without every interaction view model reacting to saves.
    /// </remarks>
    event Action<string>? Saving;
}
