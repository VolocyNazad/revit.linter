using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.Infrastructure.Services;

/// <summary>
/// Publishes the Revit application events the add-in host observes on behalf of interaction view models
/// and feature modules.
/// </summary>
/// <remarks>
/// The host's Revit event handlers call <see cref="Raise(RevitEventType)"/> or
/// <see cref="Raise(DocumentLifecycleOccurrence)"/>; subscribers listen to the corresponding event. The
/// class holds no Revit API dependency, so its fan-out can be reasoned about without a live Revit process.
/// </remarks>
internal sealed class RevitEventSource : IRevitEventSource, IRevitDocumentChangeSource, IDocumentLifecycleOccurrenceSource
{
    /// <inheritdoc />
    public event Action<RevitEventType>? Changed;

    /// <inheritdoc />
    public event Action<DocumentLifecycleOccurrence>? Occurred;

    /// <inheritdoc />
    public event Action<string>? Saving;

    /// <inheritdoc />
    public event Action<RevitDocumentChange>? DocumentChanged;

    /// <summary>Notifies every subscribed view model about one observed Revit event.</summary>
    /// <param name="revitEventType">The kind of Revit change that occurred.</param>
    public void Raise(RevitEventType revitEventType) => Changed?.Invoke(revitEventType);

    /// <summary>Notifies every subscribed feature about one document lifecycle event.</summary>
    /// <param name="lifecycleOccurrence">The document lifecycle event.</param>
    public void Raise(DocumentLifecycleOccurrence lifecycleOccurrence) => Occurred?.Invoke(lifecycleOccurrence);

    /// <summary>Notifies every subscribed view model that a document is about to be saved.</summary>
    /// <param name="documentTitle">The title of the document being saved.</param>
    public void RaiseSaving(string documentTitle) => Saving?.Invoke(documentTitle);

    /// <summary>Notifies every subscribed view model about one document change with its details.</summary>
    /// <param name="change">The document change.</param>
    public void RaiseDocumentChanged(RevitDocumentChange change) => DocumentChanged?.Invoke(change);
}
