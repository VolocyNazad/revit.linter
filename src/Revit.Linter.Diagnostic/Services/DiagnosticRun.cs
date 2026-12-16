using Microsoft.Extensions.Logging;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Services;
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Linter.ElementIgnoring.Abstractions.Services;
using System.Diagnostics;

namespace Revit.Linter.Diagnostic.Services;

/// <summary>Executes the diagnostics of one document one step at a time.</summary>
/// <remarks>
/// The run collects the steps before the first one starts, so its progress is known from the beginning.
/// A disabled diagnostic contributes no step, while a diagnostic that a filter or the ignore list skips
/// finishes its step without checking anything. The run owns the catalog snapshot until it is disposed.
/// </remarks>
internal sealed class DiagnosticRun : IDiagnosticRun
{
    private static readonly long ProgressIntervalTicks =
        Stopwatch.Frequency * 200 / 1000;

    private readonly IDiagnosticCatalogSnapshotLease _lease;
    private readonly IDiagnosticReportSender _reportSender;
    private readonly IDiagnosticRunDurationStore _runDurationStore;
    private readonly IDocumentQueryService _documentQueries;
    private readonly ILogger _logger;
    private readonly Document _document;
    private readonly View? _view;
    private readonly DiagnosticRunOptions _options;
    private readonly DiagnosticRunMetrics _metrics = new();
    private readonly IIgnoredElements _ignoredElements;
    private readonly IReadOnlyList<RunStep> _steps;
    private IReadOnlyList<Element> _elements = [];
    private int _nextStep;
    private int _completedSteps;
    private long _lastProgressTicks;
    private DiagnosticServiceResult _result = DiagnosticServiceResult.Success;
    private int _disposed;

    /// <summary>Initializes a run and collects its planned steps.</summary>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="view">The optional view context.</param>
    /// <param name="options">What the run measures and records.</param>
    /// <param name="catalog">Provides the snapshot of the enabled diagnostics.</param>
    /// <param name="ignoreElementDetector">Provides the ignore list of the document.</param>
    /// <param name="reportSender">Receives the findings.</param>
    /// <param name="runDurationStore">Keeps the duration the checks pane shows.</param>
    /// <param name="documentQueries">Collects the elements the element diagnostics check.</param>
    /// <param name="logger">Writes the run metrics and the failures.</param>
    public DiagnosticRun(
        Document document,
        View? view,
        DiagnosticRunOptions options,
        IDiagnosticCatalog catalog,
        IIgnoreElementDetector ignoreElementDetector,
        IDiagnosticReportSender reportSender,
        IDiagnosticRunDurationStore runDurationStore,
        IDocumentQueryService documentQueries,
        ILogger logger)
    {
        _document = document;
        _view = view;
        _options = options;
        _reportSender = reportSender;
        _runDurationStore = runDurationStore;
        _documentQueries = documentQueries;
        _logger = logger;

        _lease = catalog.AcquireSnapshot();
        try
        {
            DiagnosticCatalogSnapshot snapshot = _lease.Snapshot;
            _metrics.LogStarted(logger, document, view is not null, snapshot);
            _ignoredElements = ignoreElementDetector.GetIgnoredElements(document);
            _steps = CreateSteps(snapshot, options, _ignoredElements);
        }
        catch
        {
            _lease.Dispose();
            throw;
        }

        Progress = CreateProgress(0);
    }

    /// <inheritdoc />
    public DiagnosticRunProgress Progress { get; private set; }

    /// <inheritdoc />
    public bool IsCompleted => _completedSteps >= _steps.Count;

    /// <inheritdoc />
    public DiagnosticServiceResult Result => _result;

    /// <inheritdoc />
    public DiagnosticServiceResult ExecuteNextStep(
        CancellationToken cancellationToken = default,
        IProgress<DiagnosticRunProgress>? progress = null)
    {
        if (IsCompleted) return _result;

        cancellationToken.ThrowIfCancellationRequested();
        RunStep step = _steps[_nextStep++];
        _lastProgressTicks = 0;
        if (step is ElementStep)
            progress?.Report(CreateProgress(_nextStep - 1, 0, _elements.Count));

        switch (step)
        {
            case DocumentStep documentStep:
                if (!DiagnosticRunSteps.ExecuteDocument(
                        documentStep.Registration,
                        _document,
                        _ignoredElements,
                        _options,
                        _reportSender,
                        _runDurationStore,
                        _logger,
                        cancellationToken))
                    _result = DiagnosticServiceResult.Failed;
                break;
            case CollectElementsStep:
                CollectElements();
                break;
            case ElementStep elementStep:
                if (!DiagnosticRunSteps.ExecuteElement(
                        elementStep.Registration,
                        _document,
                        _elements,
                        _view,
                        _ignoredElements,
                        _options,
                        _reportSender,
                        _runDurationStore,
                        _logger,
                        cancellationToken,
                        (completed, total) => ReportElementProgress(progress, completed, total)))
                    _result = DiagnosticServiceResult.Failed;
                break;
        }

        // The step index is advanced before the step runs, so a step that the token stopped must not
        // count as completed: the run would report success after checking only part of the model.
        _completedSteps = _nextStep;
        Progress = CreateProgress(_completedSteps);
        progress?.Report(Progress);
        return _result;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

        _lease.Dispose();
        if (IsCompleted)
            _metrics.LogCompleted(_logger, _document, _view is not null, _result);
        else
            _metrics.LogStopped(_logger, _document, _view is not null, _nextStep, _steps.Count);
        DiagnosticRunMetrics.LogQueryStatistics(_logger, _documentQueries);
    }

    private void CollectElements()
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        try
        {
            _elements = _documentQueries.GetElements(_document, _view);
        }
        catch (Exception exception)
        {
            // Without the collected elements every element diagnostic would fail the same way, so the
            // remaining steps are dropped and the run reports the failure once.
            _logger.LogError(
                exception,
                "The element collection of {DocumentTitle} failed, so the element diagnostics did not run",
                _document.Title);
            _result = DiagnosticServiceResult.Failed;
            _nextStep = _steps.Count;
            return;
        }

        DiagnosticRunMetrics.LogElementCollection(
            _logger, _document, _elements.Count, stopwatch.ElapsedMilliseconds);
    }

    private void ReportElementProgress(
        IProgress<DiagnosticRunProgress>? progress, int completed, int total)
    {
        long now = Stopwatch.GetTimestamp();
        if (completed != 1 && _lastProgressTicks != 0 && now - _lastProgressTicks < ProgressIntervalTicks)
            return;

        _lastProgressTicks = now;
        Progress = CreateProgress(_nextStep - 1, completed, total);
        progress?.Report(Progress);
    }

    private DiagnosticRunProgress CreateProgress(
        int completedSteps, int currentStepCompleted = 0, int currentStepTotal = 0)
    {
        string? nextCode = completedSteps < _steps.Count ? _steps[completedSteps].Code : null;
        int completedChecks = 0;
        int totalChecks = 0;
        for (int index = 0; index < _steps.Count; index++)
        {
            if (_steps[index] is CollectElementsStep) continue;
            totalChecks++;
            if (index < completedSteps) completedChecks++;
        }

        return new DiagnosticRunProgress(
            completedSteps,
            _steps.Count,
            nextCode,
            currentStepCompleted,
            currentStepTotal,
            completedChecks,
            totalChecks);
    }

    // A disabled diagnostic contributes no step. An on-demand diagnostic is skipped by an incremental
    // run; a full run keeps it, which is the only kind of run that reaches this list. An ignored-only
    // pass also drops every diagnostic without an ignore entry, so it never collects the elements of a
    // document whose ignores cover only document diagnostics.
    private static IReadOnlyList<RunStep> CreateSteps(
        DiagnosticCatalogSnapshot snapshot, DiagnosticRunOptions options, IIgnoredElements ignoredElements)
    {
        bool ignoredOnly = options.IgnoredMode == DiagnosticIgnoredMode.IgnoredOnly;
        var steps = new List<RunStep>(
            snapshot.DocumentDiagnostics.Count + snapshot.ElementDiagnostics.Count + 1);

        foreach (DocumentDiagnosticRegistration registration in snapshot.DocumentDiagnostics)
        {
            if (!registration.State.IsEnabled) continue;
            if (options.SkipOnDemand && registration.Identity.RunsOnDemand) continue;
            if (ignoredOnly && !ignoredElements.IsDocumentIgnored(registration.Identity.Code)) continue;
            steps.Add(new DocumentStep(registration));
        }

        if (!ignoredOnly)
            steps.Add(CollectElementsStep.Instance);

        foreach (ElementDiagnosticRegistration registration in snapshot.ElementDiagnostics)
        {
            if (!registration.State.IsEnabled) continue;
            if (options.SkipOnDemand && registration.Identity.RunsOnDemand) continue;
            if (ignoredOnly
                && !ignoredElements.IsDocumentIgnored(registration.Identity.Code)
                && !ignoredElements.HasIgnoredElements(registration.Identity.Code))
                continue;

            // The elements are collected only when at least one element diagnostic survived the ignores.
            if (ignoredOnly && (steps.Count == 0 || steps[steps.Count - 1] is not ElementStep))
                steps.Add(CollectElementsStep.Instance);
            steps.Add(new ElementStep(registration));
        }

        return steps;
    }

    private abstract record RunStep(string? Code);

    private sealed record DocumentStep(DocumentDiagnosticRegistration Registration)
        : RunStep(Registration.Identity.Code);

    private sealed record ElementStep(ElementDiagnosticRegistration Registration)
        : RunStep(Registration.Identity.Code);

    private sealed record CollectElementsStep() : RunStep((string?)null)
    {
        public static CollectElementsStep Instance { get; } = new();
    }
}
