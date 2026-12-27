using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI.Events;
using Microsoft.Extensions.Logging;
using Revit.Context.Abstractions.Services;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementChangesProvider.Abstractions.Models;
using Revit.Linter.ElementChangesProvider.Abstractions.Services;
using Revit.Linter.PracticalTourPresenter.Interactions.Abstractions;
#if AFTER2024
using Revit.Linter.ThemeManaging.Abstractions.Services;
#endif
using Revit.Linter.WelcomePresenter.Abstractions.Services;

namespace Revit.Linter.Infrastructure.Services;

/// <summary>
/// Subscribes the add-in to the Revit application events and handles them.
/// </summary>
/// <remarks>
/// <para>
/// The service takes the Revit objects from <see cref="IRevitUiContext"/>, so no other type subscribes to
/// a Revit application event: <see cref="Start"/> adds every handler and <see cref="Dispose"/> removes
/// it in reverse order. A document change sends its elements through
/// <see cref="IElementChangesSender"/> after the rollback and probe filter, then raises the event for
/// the panes, so one subscription serves both.
/// </para>
/// <para>
/// The host resolves this service once, after it initializes the Revit context, and disposes it before
/// Revit shuts the add-in down. When the Revit context starts proxying the application events, the
/// handlers observe the proxy and this adapter is removed.
/// </para>
/// </remarks>
internal sealed class RevitApplicationEvents(
    IRevitUiContext revitContext,
    RevitEventSource eventSource,
    IElementChangesSender elementChangesSender,
    IDocumentEventSuppression documentEventSuppression,
    IUserInterfaceActivityStream activityStream,
    DiagnosticPanesVisibility panesVisibility,
    IPracticalTour practicalTour,
    TutorialSampleOpenRequest tutorialSampleOpenRequest,
    ITutorialSampleCopyService tutorialSampleCopyService,
    IConfigurationPaths configurationPaths,
    IRevitIdlingScheduler idlingScheduler,
#if AFTER2024
    IThemeService themeService,
#endif
    ILogger<RevitApplicationEvents> logger) : IDisposable
{
    private readonly List<(Action Subscribe, Action Unsubscribe)> _subscriptions = [];
    private bool _started;

    /// <summary>Subscribes the handlers to every observed Revit application event.</summary>
    /// <exception cref="System.InvalidOperationException">The Revit context has not been initialized yet.</exception>
    public void Start()
    {
        if (_started) return;

        UIControlledApplication application = revitContext.UIControlledApplication
            ?? throw new InvalidOperationException("The Revit context has not been initialized.");
        ControlledApplication controlledApplication = application.ControlledApplication;

#if AFTER2024
        ApplyCurrentTheme();
#endif

        Add(() => controlledApplication.DocumentCreating += DocumentCreating,
            () => controlledApplication.DocumentCreating -= DocumentCreating);
        Add(() => controlledApplication.DocumentCreated += DocumentCreated,
            () => controlledApplication.DocumentCreated -= DocumentCreated);
        Add(() => controlledApplication.DocumentOpening += DocumentOpening,
            () => controlledApplication.DocumentOpening -= DocumentOpening);
        Add(() => controlledApplication.DocumentOpened += DocumentOpened,
            () => controlledApplication.DocumentOpened -= DocumentOpened);
        Add(() => controlledApplication.DocumentClosing += DocumentClosing,
            () => controlledApplication.DocumentClosing -= DocumentClosing);
        Add(() => controlledApplication.DocumentClosed += DocumentClosed,
            () => controlledApplication.DocumentClosed -= DocumentClosed);
        Add(() => controlledApplication.DocumentChanged += DocumentChanged,
            () => controlledApplication.DocumentChanged -= DocumentChanged);
        Add(() => controlledApplication.DocumentSaving += DocumentSaving,
            () => controlledApplication.DocumentSaving -= DocumentSaving);
        Add(() => controlledApplication.DocumentSavingAs += DocumentSavingAs,
            () => controlledApplication.DocumentSavingAs -= DocumentSavingAs);
        Add(() => controlledApplication.DocumentSaved += DocumentSaved,
            () => controlledApplication.DocumentSaved -= DocumentSaved);
        Add(() => controlledApplication.DocumentSavedAs += DocumentSavedAs,
            () => controlledApplication.DocumentSavedAs -= DocumentSavedAs);
        Add(() => controlledApplication.DocumentSynchronizingWithCentral += DocumentSynchronizingWithCentral,
            () => controlledApplication.DocumentSynchronizingWithCentral -= DocumentSynchronizingWithCentral);
        Add(() => controlledApplication.DocumentSynchronizedWithCentral += DocumentSynchronizedWithCentral,
            () => controlledApplication.DocumentSynchronizedWithCentral -= DocumentSynchronizedWithCentral);
        Add(() => controlledApplication.FamilyLoadedIntoDocument += FamilyLoadedIntoDocument,
            () => controlledApplication.FamilyLoadedIntoDocument -= FamilyLoadedIntoDocument);
        Add(() => application.ViewActivated += ViewActivated,
            () => application.ViewActivated -= ViewActivated);
#if AFTER2024
        Add(() => application.ThemeChanged += ThemeChanged,
            () => application.ThemeChanged -= ThemeChanged);
#endif

        foreach ((Action subscribe, _) in _subscriptions) subscribe();
        _started = true;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        for (int index = _subscriptions.Count - 1; index >= 0; index--)
            _subscriptions[index].Unsubscribe();

        _subscriptions.Clear();
        _started = false;
    }

    private void Add(Action subscribe, Action unsubscribe) => _subscriptions.Add((subscribe, unsubscribe));

    private void DocumentOpening(object? sender, DocumentOpeningEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;
        panesVisibility.Remember();
    }

    private void DocumentCreating(object? sender, DocumentCreatingEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;
        panesVisibility.Remember();
    }

    private void DocumentOpened(object? sender, DocumentOpenedEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;

        eventSource.Raise(RevitEventType.DocumentOpened);
        eventSource.Raise(new DocumentLifecycleOccurrence(
            DocumentLifecycleOccurrenceType.Opened, e.Document.Title, DateTimeOffset.Now));
        activityStream.Publish(new DocumentOpenedActivity());
        // Revit hides the add-in panes when the last document closes and leaves them hidden in the
        // next one: open the panes that were open before, then let the tour hide its own pane below.
        panesVisibility.Restore();
        // Revit restores the previous pane layout when a document opens: hide the tour pane here,
        // after the tour observed the document, when no session fills it. An active session (for
        // example waiting for a document) keeps its pane.
        practicalTour.HidePaneIfInactive();
    }

    private void DocumentClosing(object? sender, DocumentClosingEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;

        panesVisibility.Remember();

        try
        {
            eventSource.Raise(new DocumentLifecycleOccurrence(
                DocumentLifecycleOccurrenceType.Closing, e.Document.Title, DateTimeOffset.Now));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to publish the document closing event");
        }

        try
        {
            tutorialSampleOpenRequest.TrackClosing(e.DocumentId, e.Document.PathName);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to track a closing tutorial document");
        }
    }

    private void DocumentClosed(object? sender, DocumentClosedEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;

        eventSource.Raise(RevitEventType.DocumentClosed);

        try
        {
            if (!tutorialSampleOpenRequest.TryReleaseClosed(e.DocumentId, out string? path)
                || path is null) return;

            tutorialSampleCopyService.DeleteCopy(path, configurationPaths.RevitVersion);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to release a closed tutorial document");
        }
    }

    private void ViewActivated(object? sender, ViewActivatedEventArgs e)
    {
        eventSource.Raise(RevitEventType.ViewActivated);

        if (e.CurrentActiveView is null || e.PreviousActiveView is null) return;
        if (e.CurrentActiveView.Document.Equals(e.PreviousActiveView.Document)) return;

        eventSource.Raise(RevitEventType.DocumentFocusChanged);
        activityStream.Publish(new DocumentFocusChangedActivity());
    }

    private void DocumentCreated(object? sender, DocumentCreatedEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;

        eventSource.Raise(RevitEventType.DocumentCreated);
        eventSource.Raise(new DocumentLifecycleOccurrence(
            DocumentLifecycleOccurrenceType.Opened, e.Document.Title, DateTimeOffset.Now));
        activityStream.Publish(new DocumentOpenedActivity());
        // Same document-switch cases as for an opened document: see DocumentOpened.
        panesVisibility.Restore();
        practicalTour.HidePaneIfInactive();
    }

    // A visualization is view state that must not be written to the file or the central model. The
    // save events are raised while the document may still be modified, so the report restores its
    // visualization before Revit writes the document.
    private void DocumentSaving(object? sender, DocumentSavingEventArgs e)
        => eventSource.RaiseSaving(e.Document.Title);

    private void DocumentSavingAs(object? sender, DocumentSavingAsEventArgs e)
        => eventSource.RaiseSaving(e.Document.Title);

    private void DocumentSynchronizingWithCentral(
        object? sender, DocumentSynchronizingWithCentralEventArgs e)
        => eventSource.RaiseSaving(e.Document.Title);

    private void DocumentSynchronizedWithCentral(
        object? sender, DocumentSynchronizedWithCentralEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;
        if (e.Status != RevitAPIEventStatus.Succeeded) return;
        eventSource.Raise(new DocumentLifecycleOccurrence(
            DocumentLifecycleOccurrenceType.Synchronized, e.Document.Title, DateTimeOffset.Now));
    }

    // A save under another name changes the document title without changing the model, so the panes
    // that show the title or select a document by it hear about the save itself.
    private void DocumentSaved(object? sender, DocumentSavedEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;
        if (e.Status != RevitAPIEventStatus.Succeeded) return;
        PublishDocumentSaved(e.Document);
    }

    private void DocumentSavedAs(object? sender, DocumentSavedAsEventArgs e)
    {
        if (documentEventSuppression.IsActive) return;
        if (e.Status != RevitAPIEventStatus.Succeeded) return;
        PublishDocumentSaved(e.Document);
    }

    // Revit updates the title and path of a document saved under another name after the save event
    // returns, so the panes read them on the next idle step instead of inside the event handler.
    private void PublishDocumentSaved(Document document)
    {
        try
        {
            _ = idlingScheduler.RunAsync(_ =>
            {
                eventSource.Raise(RevitEventType.DocumentSaved);
                if (document.IsValidObject)
                    eventSource.Raise(new DocumentLifecycleOccurrence(
                        DocumentLifecycleOccurrenceType.Saved, document.Title, DateTimeOffset.Now));
            });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to publish the document-saved event");
        }
    }

    // A probe commits a transaction to make Revit validate a change and then rolls the whole change
    // back. The document ends as it was, so the panes must not treat the probe as an edit: the
    // incremental refresh and the ignore list would reload for every probe of a long check.
    // This is the only subscription to the change: it filters once, sends the element changes to the
    // subscribers that refresh a report, then raises the event for the panes.
    private void DocumentChanged(object? sender, DocumentChangedEventArgs e)
    {
        if (e.Operation is UndoOperation.TransactionRolledBack or UndoOperation.TransactionGroupRolledBack)
            return;

        var transactionNames = e.GetTransactionNames();
        foreach (string transactionName in transactionNames)
        {
            if (transactionName == DiagnosticProbeTransaction.Name)
                return;
        }

        ICollection<ElementId> created = e.GetAddedElementIds();
        ICollection<ElementId> modified = e.GetModifiedElementIds();
        ICollection<ElementId> deleted = e.GetDeletedElementIds();
        if (created.Count > 0 || modified.Count > 0 || deleted.Count > 0)
            elementChangesSender.Send(new ElementChanges(
                e.GetDocument(), created, modified, deleted, e.Operation));

        if (e.Operation == UndoOperation.TransactionUndone)
        {
            List<string> names = [];
            foreach (string transactionName in transactionNames)
                names.Add(transactionName);

            List<string> modifiedIds = new(modified.Count);
            foreach (ElementId elementId in modified)
                modifiedIds.Add(elementId.ToString());

            eventSource.RaiseDocumentChanged(new RevitDocumentChange(
                e.GetDocument().Title,
                true,
                names,
                modifiedIds));
        }

        eventSource.Raise(RevitEventType.DocumentChanged);
    }

    private void FamilyLoadedIntoDocument(object? sender, FamilyLoadedIntoDocumentEventArgs e)
        => eventSource.Raise(RevitEventType.FamilyLoadedIntoDocument);

#if AFTER2024
    private void ThemeChanged(object? sender, ThemeChangedEventArgs e) => ApplyCurrentTheme();

    private void ApplyCurrentTheme()
    {
        bool isDarkTheme = UIThemeManager.CurrentTheme == UITheme.Dark;
        themeService.ChangeTheme(isDarkTheme);
        InitExternalApplication.UpdateRibbonIcons();
    }
#endif
}
