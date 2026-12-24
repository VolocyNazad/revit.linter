// Visualization pipelines, their active state and scheduled restoration.

using Microsoft.Extensions.Logging;
using Revit.Async;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.Presentation.Models;
using System.Windows.Threading;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class DiagnosticReportViewModel
{
    private const string VisualizationAlertId = "visualization-failed";

    internal IReadOnlyList<VisualizationPipelineViewModel> CreateVisualizationPipelines(DiagnosticReport report)
    {
        if (report.Target is not Element target)
        {
            _logger.LogWarning(
                "Visualization is unavailable for diagnostic {DiagnosticCode}: report target is not a Revit element",
                report.Code);
            return [];
        }

        // Pipelines are built lazily when the UI first shows the row, by which time the target
        // may have been deleted or undone.
        ElementId? maybeTargetId = TryGetElementId(target);
        if (maybeTargetId is null)
        {
            _logger.LogWarning(
                "Visualization is unavailable for diagnostic {DiagnosticCode}: target element is no longer valid",
                report.Code);
            return [];
        }

        ElementDiagnosticRegistration? registration = FindElementRegistration(report.Code);
        if (registration is null)
        {
            _logger.LogWarning(
                "Visualization is unavailable for diagnostic {DiagnosticCode}: registration was not found",
                report.Code);
            return [];
        }

        IReadOnlyList<IElementVisualizationPipeline> pipelines =
            SelectVisualizationPipelines(registration, target);
        _logger.LogDebug(
            "Created {VisualizationCount} visualization pipelines for diagnostic {DiagnosticCode}",
            pipelines.Count, report.Code);

        VisualizationRequest request = new(
            report,
            target,
            maybeTargetId,
            report.TargetDependencies?.OfType<Element>().ToArray() ?? [],
            pipelines.Count);

        return pipelines
            .Select(pipeline => new VisualizationPipelineViewModel
            {
                Title = pipeline.Value,
                Pipeline = pipeline,
                ShowDelegate = (selectedFromMenu, cancellationToken) =>
                    ShowVisualizationAsync(request, pipeline, selectedFromMenu, cancellationToken)
            })
            .ToArray();
    }

    // A finding whose target is a view is visualized by opening that view: the target-view pipeline
    // replaces the pipelines that would run in the three-dimensional visualization view. A configured
    // rule keeps the pipelines it declares, because the product rules of built-in findings do not
    // apply to it.
    private static IReadOnlyList<IElementVisualizationPipeline> SelectVisualizationPipelines(
        ElementDiagnosticRegistration registration,
        Element target)
    {
        IElementVisualizationPipeline[] targetViewPipelines = registration.VisualizationPipelines
            .Where(pipeline => pipeline is ITargetViewVisualizationPipeline)
            .ToArray();
        if (target is View && targetViewPipelines.Length > 0)
            return targetViewPipelines;

        IElementVisualizationPipeline[] otherPipelines = registration.VisualizationPipelines
            .Where(pipeline => pipeline is not ITargetViewVisualizationPipeline)
            .ToArray();
        return otherPipelines.Length > 0 ? otherPipelines : registration.VisualizationPipelines;
    }

    // Row creation and pipeline creation both resolve the diagnostic by its report code.
    private ElementDiagnosticRegistration? FindElementRegistration(string code) =>
        _elementRegistrationsByCode.TryGetValue(code, out ElementDiagnosticRegistration? registration)
            ? registration
            : null;

    // Row creation only needs to know whether pipelines exist and how many; building the arrays per
    // row allocated on every finding. The arrays themselves are built lazily when the menu opens.
    private static int CountVisualizationPipelines(
        ElementDiagnosticRegistration registration, Element target)
    {
        IReadOnlyList<IElementVisualizationPipeline> pipelines = registration.VisualizationPipelines;
        int targetViewCount = 0;
        for (int index = 0; index < pipelines.Count; index++)
        {
            if (pipelines[index] is ITargetViewVisualizationPipeline)
                targetViewCount++;
        }

        if (target is View && targetViewCount > 0)
            return targetViewCount;

        int otherCount = pipelines.Count - targetViewCount;
        return otherCount > 0 ? otherCount : pipelines.Count;
    }

    private async Task ShowVisualizationAsync(
        VisualizationRequest request,
        IElementVisualizationPipeline pipeline,
        bool selectedFromMenu,
        CancellationToken cancellationToken)
    {
        _preferredVisualizationName = pipeline.Value;
        if (!CanShowVisualization(request, pipeline)) return;

        try
        {
            (bool success, bool restoredOnly) = await RevitTask.RunAsync(
                _ => ApplyVisualization(request, pipeline, cancellationToken));

            if (!success && !restoredOnly)
                ShowReportAlert(
                    VisualizationAlertId,
                    VisualizationFailedTitle,
                    VisualizationFailedMessage,
                    AlertSeverity.Error);
            else if (success && !restoredOnly)
                _activityStream.Publish(new VisualizationAppliedActivity(
                    request.Report.Code, selectedFromMenu, request.PipelineCount));
        }
        catch (OperationCanceledException)
        {
            // A canceled request is not a failure: the visualization keeps the state it had, and the
            // user gets no message for an operation they stopped.
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Visualization {VisualizationName} failed for diagnostic {DiagnosticCode}, target {TargetId}",
                pipeline.Value, request.Report.Code, request.TargetId);

            // The failure is feedback, not an unhandled command failure: an exception that leaves the
            // command reaches the WPF dispatcher, and Revit closes the whole session when it does.
            ShowReportAlert(
                VisualizationAlertId,
                VisualizationFailedTitle,
                VisualizationFailedMessage,
                AlertSeverity.Error);
        }
    }

    // A report row outlives the Revit state it was built from, so every precondition is checked again
    // right before the pipeline runs, and a request that can no longer be served is logged instead of
    // thrown.
    private bool CanShowVisualization(VisualizationRequest request, IElementVisualizationPipeline pipeline)
    {
        Document document = request.Report.Document;
        if (document is not { IsValidObject: true })
        {
            _logger.LogWarning(
                "Visualization {VisualizationName} skipped for diagnostic {DiagnosticCode}: " +
                "report document is no longer valid",
                pipeline.Value, request.Report.Code);
            return false;
        }

        if (request.Target is not { IsValidObject: true })
        {
            _logger.LogWarning(
                "Visualization {VisualizationName} skipped for diagnostic {DiagnosticCode}: " +
                "target element is no longer valid",
                pipeline.Value, request.Report.Code);
            return false;
        }

        _logger.LogInformation(
            "Visualization requested: {VisualizationName}, diagnostic {DiagnosticCode}, target {TargetId}",
            pipeline.Value, request.Report.Code, request.TargetId);

        Document? activeDocument = _revitContext.ActiveDocument;
        if (activeDocument is null || !activeDocument.Equals(document))
        {
            _logger.LogWarning(
                "Visualization {VisualizationName} skipped for diagnostic {DiagnosticCode}: " +
                "report document is not active",
                pipeline.Value, request.Report.Code);
            return false;
        }

        return true;
    }

    // Runs on the Revit API context: switches between the active visualization and the requested one,
    // then applies the pipeline.
    private (bool Success, bool RestoredOnly) ApplyVisualization(
        VisualizationRequest request,
        IElementVisualizationPipeline pipeline,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Document document = request.Report.Document;
        Document? currentDocument = _revitContext.ActiveDocument;
        if (currentDocument is null || !currentDocument.Equals(document))
            throw new InvalidOperationException("The report document is no longer active.");
        if (!request.Target.IsValidObject)
            throw new InvalidOperationException("The visualization target is no longer valid.");

        if (IsActiveVisualization(request, pipeline))
        {
            // The report row may outlive a view switch or a document switch. When its visualization is
            // still applied but its view is not on screen, the eye brings the view back instead of
            // turning the visualization off.
            if (TryShowActiveVisualizationView(document))
            {
                _logger.LogInformation(
                    "Visualization {VisualizationName} for diagnostic {DiagnosticCode} is active; " +
                    "activated its view",
                    pipeline.Value, request.Report.Code);
                return (true, true);
            }

            _logger.LogInformation(
                "Visualization {VisualizationName} for diagnostic {DiagnosticCode} is already active; " +
                "restoring it",
                pipeline.Value, request.Report.Code);
            RestoreActiveVisualization();
            return (true, true);
        }

        RestorePreviousVisualization(pipeline);

        // The heat map colours the same view through its own overrides; showing a finding first restores
        // its colours, so the two reversible sessions never write stale graphics over each other.
        RestoreActiveHeatmap();

        (bool applied, ElementId viewId, bool referenceEnabled) = ApplyPipeline(request, pipeline);
        if (applied)
        {
            _activeVisualizationPipeline = pipeline;
            _activeVisualizationTargetId = request.TargetId;
            _activeVisualizationDocument = request.Report.Document;
            _activeVisualizationViewId = viewId;
            _activeVisualizationReferenceEnabled = referenceEnabled;
            _activeVisualizationCode = pipeline.Identity.Code;
            _activeVisualizationTitle = pipeline.Value;
            RefreshVisualizationStates();
        }

        return (applied, false);
    }

    private bool IsActiveVisualization(VisualizationRequest request, IElementVisualizationPipeline pipeline)
        => _activeVisualizationPipeline is not null
        && _activeVisualizationDocument is { IsValidObject: true } activeDocument
        && activeDocument.Equals(request.Report.Document)
        && string.Equals(_activeVisualizationCode, pipeline.Identity.Code, StringComparison.Ordinal)
        && string.Equals(_activeVisualizationTitle, pipeline.Value, StringComparison.Ordinal)
        && _activeVisualizationTargetId?.Equals(request.TargetId) == true
        && IsActiveVisualizationViewValid(activeDocument);

    private bool IsActiveVisualizationViewValid(Document document)
        => _activeVisualizationViewId is { } viewId && document.GetElement(viewId) is View;

    // The user may be drawing in a plan or working in another document while the visualization stays
    // applied in its own view. The eye brings that view back, so the first click after the user leaves
    // the view shows the finding instead of turning it off.
    private bool TryShowActiveVisualizationView(Document document)
    {
        if (_activeVisualizationViewId is not { } viewId) return false;
        if (document.GetElement(viewId) is not View view) return false;
        if (document.ActiveView is { } activeView && activeView.Id.Equals(view.Id)) return false;

        _visualizationViewProvider.Activate(view);
        return true;
    }

    // The previous visualization may no longer be restorable, for example after the user deleted its
    // view or undid it. The pipeline logs that failure, and the request the user has just made must
    // not be blocked by it.
    private void RestorePreviousVisualization(IElementVisualizationPipeline pipeline)
    {
        try
        {
            RestoreActiveVisualization();
            return;
        }
        catch (Exception)
        {
            ClearActiveVisualization();
        }

        _logger.LogWarning(
            "The active visualization could not be restored before showing " +
            "{VisualizationName}; applying the requested visualization anyway",
            pipeline.Value);
    }

    private (bool Applied, ElementId ViewId, bool ReferenceEnabled) ApplyPipeline(
        VisualizationRequest request, IElementVisualizationPipeline pipeline)
    {
        Document document = request.Report.Document;
        var elementSets = new Dictionary<string, IReadOnlyCollection<ElementId>>
        {
            [ElementVisualizationSetKeys.Target] = [request.TargetId],
            [ElementVisualizationSetKeys.Dependencies] = request.Dependencies
                .Select(TryGetElementId)
                .OfType<ElementId>()
                .ToArray()
        };

        // Opening the found view is the visualization for a view finding: the target-view pipeline
        // runs in that view, and no three-dimensional visualization view is created.
        if (pipeline is ITargetViewVisualizationPipeline && request.Target is View targetView)
            return (
                pipeline.Apply(new(document, targetView, elementSets, _visualizationViewProvider.Activate)),
                targetView.Id,
                false);

        // Visualization views cannot be created in family documents,
        // so the pipeline applies to the active view as-is.
        if (document.IsFamilyDocument)
        {
            if (document.ActiveView is not { } activeView)
                throw new InvalidOperationException("The family document has no active view.");
            return (pipeline.Apply(new(document, activeView, elementSets)), activeView.Id, false);
        }

        View3D visualizationView = _visualizationViewProvider.GetOrCreateView();
        bool referenceEnabled;
        try
        {
            referenceEnabled = _visualizationViewReference.Apply(document, visualizationView);
        }
        catch
        {
            _visualizationViewReference.Release(document, visualizationView);
            throw;
        }

        try
        {
            bool applied = pipeline.Apply(
                new(document, visualizationView, elementSets, _visualizationViewProvider.Activate));
            if (!applied && referenceEnabled)
                _visualizationViewReference.Release(document, visualizationView);
            return (applied, visualizationView.Id, applied && referenceEnabled);
        }
        catch
        {
            if (referenceEnabled)
                _visualizationViewReference.Release(document, visualizationView);
            throw;
        }
    }

    private void RestoreActiveVisualization()
    {
        IElementVisualizationPipeline? pipeline = _activeVisualizationPipeline;
        if (pipeline is not null)
        {
            ReleaseVisualizationReference();
            _logger.LogInformation(
                "Restoring active visualization {VisualizationName} for diagnostic {DiagnosticCode}",
                pipeline.Value, pipeline.Identity.Code);
            pipeline.Restore();
        }
        ClearActiveVisualization();
    }

    // A manual Undo of the visualization's transaction group returns the view without telling the app.
    // The view id among the changed elements identifies that undo; a model edit or an undo of an edit
    // leaves the visualization applied.
    private void RevitDocumentChangeSource_DocumentChanged(RevitDocumentChange change)
    {
        if (!change.IsUndo) return;
        if (_activeVisualizationPipeline is null) return;
        if (_activeVisualizationDocument is not { IsValidObject: true } document) return;
        if (!string.Equals(document.Title, change.DocumentTitle, StringComparison.Ordinal)) return;
        if (_activeVisualizationViewId is not { } viewId) return;

        bool viewWasChanged = change.ModifiedElementIds.Contains(viewId.ToString());
        _logger.LogInformation(
            "Undo changed {ElementCount} elements while visualization {VisualizationName} is active; " +
            "visualization view {ViewId} is {ViewState}",
            change.ModifiedElementIds.Count,
            _activeVisualizationPipeline.Value,
            viewId,
            viewWasChanged ? "included" : "not included");
        if (!viewWasChanged) return;

        _logger.LogInformation(
            "Undo changed visualization view {ViewId}; clearing the active visualization", viewId);
        try
        {
            RestoreActiveVisualization();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to restore the active visualization after undo");
            ClearActiveVisualization();
        }
    }

    private void ReleaseVisualizationReference()
    {
        if (!_activeVisualizationReferenceEnabled) return;
        if (_activeVisualizationDocument is not { IsValidObject: true } document) return;
        if (_activeVisualizationViewId is not { } viewId) return;
        if (document.GetElement(viewId) is not View3D view) return;

        try
        {
            _visualizationViewReference.Release(document, view);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to release the reference state of visualization view {ViewId}",
                viewId);
        }
    }

    private void ClearActiveVisualization()
    {
        _activeVisualizationPipeline = null;
        _activeVisualizationTargetId = null;
        _activeVisualizationDocument = null;
        _activeVisualizationViewId = null;
        _activeVisualizationReferenceEnabled = false;
        _activeVisualizationCode = null;
        _activeVisualizationTitle = null;
        RefreshVisualizationStates();
    }

    // Marks the rows whose data matches the applied visualization. The live check recreates a row when
    // its target changes, so the match uses the diagnostic code, the target and the pipeline name
    // instead of the row or pipeline object.
    private void RefreshVisualizationStates()
    {
        (string? documentTitle, string? code, ElementId? targetId, string? title) = ActiveVisualizationState();
        Dispatcher? dispatcher = _dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted) return;
        if (!dispatcher.CheckAccess())
        {
            _ = dispatcher.InvokeAsync(RefreshVisualizationStates);
            return;
        }

        foreach (DiagnosticReportItemViewModel item in Collection.ToArray())
            item.RefreshVisualizationState(documentTitle, code, targetId, title);
    }

    private void RefreshVisualizationState(DiagnosticReportItemViewModel item)
    {
        (string? documentTitle, string? code, ElementId? targetId, string? title) = ActiveVisualizationState();
        item.RefreshVisualizationState(documentTitle, code, targetId, title);
    }

    private (string? DocumentTitle, string? Code, ElementId? TargetId, string? Title) ActiveVisualizationState()
        => (
            _activeVisualizationDocument is { IsValidObject: true } document ? document.Title : null,
            _activeVisualizationCode,
            _activeVisualizationTargetId,
            _activeVisualizationTitle);

    // The live check removes the row of a changed target and adds a new one only when the finding is
    // still there. A visualization whose finding disappears has no eye left to turn it off, so it is
    // restored as soon as the check finishes.
    private void ClearActiveVisualizationIfItsFindingDisappeared(Document document)
    {
        if (_activeVisualizationPipeline is null) return;
        if (_activeVisualizationDocument is not { IsValidObject: true } activeDocument) return;
        if (!activeDocument.Equals(document)) return;
        if (HasRowForActiveVisualization(document)) return;

        // An on-demand check did not run during the live refresh, so a missing row only means its
        // target changed. Keeping the visualization lets the user keep drawing in it; a real run
        // clears the report and restores it through the explicit path.
        if (ActiveVisualizationRunsOnDemand()) return;

        _logger.LogInformation(
            "The finding of the active visualization is no longer in the report; restoring the visualization");
        try
        {
            RestoreActiveVisualization();
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to restore a visualization whose finding disappeared from the report");
            ClearActiveVisualization();
        }
    }

    private bool HasRowForActiveVisualization(Document document)
    {
        if (_activeVisualizationCode is not { } code) return false;
        if (_activeVisualizationTargetId is not { } targetId) return false;
        string documentTitle = document.Title;
        return Collection.Any(item =>
            string.Equals(item.DocumentTitle, documentTitle, StringComparison.Ordinal)
            && string.Equals(item.Code, code, StringComparison.Ordinal)
            && item.TargetElementId?.Equals(targetId) == true);
    }

    private bool ActiveVisualizationRunsOnDemand()
    {
        if (_activeVisualizationCode is not { } code) return false;
        ElementDiagnosticRegistration? registration = _catalogLease?.Snapshot?.ElementDiagnostics
            .FirstOrDefault(item => string.Equals(item.Identity.Code, code, StringComparison.Ordinal));
        return registration?.Identity.RunsOnDemand == true;
    }

    // Restoring a visualization starts a transaction, which Revit allows only in an API context, while the
    // report can be cleared from a WPF handler or a configuration-change notification. A failed restore
    // must not abort the clearing, so it is retried on the next Idling event; the pipeline keeps the
    // sessions it could not restore and has already logged the failure.
    private void RestoreActiveVisualizationOrSchedule()
    {
        if (_activeVisualizationPipeline is null) return;

        try
        {
            RestoreActiveVisualization();
        }
        catch (Exception)
        {
            _ = RestoreActiveVisualizationAsync();
        }
    }

    private Task RestoreActiveVisualizationAsync(CancellationToken cancellationToken = default)
    {
        if (_activeVisualizationPipeline is null) return Task.CompletedTask;

        // Concurrent Revit events share one scheduled restoration instead of queuing a task per
        // event: the in-flight run restores whatever pipeline is active when it executes, so every
        // trigger is covered without repeating the same failure streak on every event.
        lock (_restoreScheduleSync)
        {
            if (_scheduledRestore is { IsCompleted: false })
                return _scheduledRestore;
            _scheduledRestore = RunScheduledRestoreAsync(cancellationToken);
            return _scheduledRestore;
        }
    }

    private async Task RunScheduledRestoreAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _idlingScheduler.RunAsync(_ => RestoreActiveVisualization(), cancellationToken);
        }
        catch (Exception)
        {
            // The pipeline logs the failure and retains sessions that still need restoration.
        }
        finally
        {
            lock (_restoreScheduleSync) _scheduledRestore = null;
        }
    }

    // Everything one row needs to apply a pipeline, captured when the row is created so the pipeline
    // delegate does not close over the whole view model state.
    private sealed record VisualizationRequest(
        DiagnosticReport Report,
        Element Target,
        ElementId TargetId,
        Element[] Dependencies,
        int PipelineCount);
}
