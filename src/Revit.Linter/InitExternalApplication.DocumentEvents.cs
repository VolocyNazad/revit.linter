// Revit document and view events that publish UI activities, feed the interaction view models and
// maintain tutorial copies.

using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI.Events;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Infrastructure.Services;
using Revit.Linter.PracticalTourPresenter.Interactions.Abstractions;
using Revit.Linter.WelcomePresenter.Abstractions.Services;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
#if !AFTER2024
using Revit.Sugar;
#endif

namespace Revit.Linter;

internal sealed partial class InitExternalApplication
{
    // The host owns the only Revit subscription for the observed application events: each handler raises
    // the event source once for every interaction view model, then publishes the matching UI activity.
    private static RevitEventSource RevitEvents => _revitEvents
        ?? throw new InvalidOperationException("The Revit event source is not initialized yet.");

    private static void App_DocumentOpening(object? sender, DocumentOpeningEventArgs e)
    {
        if (GetService<IDocumentEventSuppression>().IsActive) return;
        GetService<DiagnosticPanesVisibility>().Remember();
    }

    private static void App_DocumentCreating(object? sender, DocumentCreatingEventArgs e)
    {
        if (GetService<IDocumentEventSuppression>().IsActive) return;
        GetService<DiagnosticPanesVisibility>().Remember();
    }

    private static void App_DocumentOpened(object? sender, DocumentOpenedEventArgs e)
    {
        if (GetService<IDocumentEventSuppression>().IsActive) return;

        RevitEvents.Raise(RevitEventType.DocumentOpened);
        GetService<IUserInterfaceActivityStream>().Publish(new DocumentOpenedActivity());
        // Revit hides the add-in panes when the last document closes and leaves them hidden in the
        // next one: open the panes that were open before, then let the tour hide its own pane below.
        GetService<DiagnosticPanesVisibility>().Restore();
        // Revit restores the previous pane layout when a document opens: hide the tour pane
        // here, after the tour observed the document, when no session fills it. An active
        // session (for example waiting for a document) keeps its pane.
        GetService<IPracticalTour>().HidePaneIfInactive();
    }

    private static void App_DocumentClosing(object? sender, DocumentClosingEventArgs e)
    {
        if (GetService<IDocumentEventSuppression>().IsActive) return;

        GetService<DiagnosticPanesVisibility>().Remember();

        try
        {
            GetService<TutorialSampleOpenRequest>().TrackClosing(e.DocumentId, e.Document.PathName);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to track a closing tutorial document");
        }
    }

    private static void App_DocumentClosed(object? sender, DocumentClosedEventArgs e)
    {
        if (GetService<IDocumentEventSuppression>().IsActive) return;

        RevitEvents.Raise(RevitEventType.DocumentClosed);

        try
        {
            if (!GetService<TutorialSampleOpenRequest>().TryReleaseClosed(e.DocumentId, out string? path)
                || path is null) return;

            GetService<ITutorialSampleCopyService>().DeleteCopy(
                path, GetService<IConfigurationPaths>().RevitVersion);
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to release a closed tutorial document");
        }
    }

    private static void App_ViewActivated(object? sender, ViewActivatedEventArgs e)
    {
        RevitEvents.Raise(RevitEventType.ViewActivated);

        if (e.CurrentActiveView is null || e.PreviousActiveView is null) return;
        if (e.CurrentActiveView.Document.Equals(e.PreviousActiveView.Document)) return;

        RevitEvents.Raise(RevitEventType.DocumentFocusChanged);
        GetService<IUserInterfaceActivityStream>().Publish(new DocumentFocusChangedActivity());
    }

    private static void App_DocumentCreated(object? sender, DocumentCreatedEventArgs e)
    {
        if (GetService<IDocumentEventSuppression>().IsActive) return;

        RevitEvents.Raise(RevitEventType.DocumentCreated);
        GetService<IUserInterfaceActivityStream>().Publish(new DocumentOpenedActivity());
        // Same document-switch cases as for an opened document: see App_DocumentOpened.
        GetService<DiagnosticPanesVisibility>().Restore();
        GetService<IPracticalTour>().HidePaneIfInactive();
    }

    // A visualization is view state that must not be written to the file or the central model. The
    // save events are raised while the document may still be modified, so the report restores its
    // visualization before Revit writes the document.
    private static void App_DocumentSaving(object? sender, DocumentSavingEventArgs e)
        => RevitEvents.RaiseSaving(e.Document.Title);

    private static void App_DocumentSavingAs(object? sender, DocumentSavingAsEventArgs e)
        => RevitEvents.RaiseSaving(e.Document.Title);

    private static void App_DocumentSynchronizingWithCentral(
        object? sender, DocumentSynchronizingWithCentralEventArgs e)
        => RevitEvents.RaiseSaving(e.Document.Title);

    // A save under another name changes the document title without changing the model, so the panes
    // that show the title or select a document by it hear about the save itself.
    private static void App_DocumentSaved(object? sender, DocumentSavedEventArgs e)
    {
        if (GetService<IDocumentEventSuppression>().IsActive) return;
        if (e.Status != RevitAPIEventStatus.Succeeded) return;
        PublishDocumentSaved();
    }

    private static void App_DocumentSavedAs(object? sender, DocumentSavedAsEventArgs e)
    {
        if (GetService<IDocumentEventSuppression>().IsActive) return;
        if (e.Status != RevitAPIEventStatus.Succeeded) return;
        PublishDocumentSaved();
    }

    // Revit updates the title and path of a document saved under another name after the save event
    // returns, so the panes read them on the next idle step instead of inside the event handler.
    private static void PublishDocumentSaved()
    {
        try
        {
            _ = GetService<IRevitIdlingScheduler>().RunAsync(
                _ => RevitEvents.Raise(RevitEventType.DocumentSaved));
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to publish the document-saved event");
        }
    }

    // A probe commits a transaction to make Revit validate a change and then rolls the whole change
    // back. The document ends as it was, so the panes must not treat the probe as an edit: the
    // incremental refresh and the ignore list would reload for every probe of a long check.
    private static void App_DocumentChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (e.Operation is UndoOperation.TransactionRolledBack or UndoOperation.TransactionGroupRolledBack)
            return;
        if (e.GetTransactionNames().Contains(DiagnosticProbeTransaction.Name)) return;

        if (e.Operation == UndoOperation.TransactionUndone)
            RevitEvents.RaiseDocumentChanged(new RevitDocumentChange(
                e.GetDocument().Title,
                true,
                [.. e.GetTransactionNames()],
                [.. e.GetModifiedElementIds().Select(elementId => elementId.ToString())]));

        RevitEvents.Raise(RevitEventType.DocumentChanged);
    }

    private static void App_FamilyLoadedIntoDocument(object? sender, FamilyLoadedIntoDocumentEventArgs e)
        => RevitEvents.Raise(RevitEventType.FamilyLoadedIntoDocument);
}
