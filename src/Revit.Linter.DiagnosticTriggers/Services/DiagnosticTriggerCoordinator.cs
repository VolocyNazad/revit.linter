using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;
using Revit.Linter.DiagnosticTriggerConfiguration;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Coordinates configuration, document events, confirmation and triggered runs.</summary>
/// <remarks>
/// Triggers are evaluated on the Revit thread. Event signals are evaluated in the host event handler and
/// scheduled for the next idle step; the closing event waits for the modal confirmation and runs its
/// checks synchronously before the document closes. Time schedules and snoozed requests use a
/// <see cref="Timer"/> that only posts work to the idle scheduler, because Revit API calls need a valid
/// Revit context. Runs are serialized in a queue and repeated signals of one trigger for one document
/// are coalesced.
/// </remarks>
internal sealed class DiagnosticTriggerCoordinator : IDiagnosticTriggerRuntime
{
    private readonly TriggerConfigurationService _configuration;
    private readonly IDocumentLifecycleOccurrenceSource _lifecycle;
    private readonly IDocumentProvider _documents;
    private readonly IPreviewFeaturesMode _previewFeaturesMode;
    private readonly IDiagnosticRunGate _runGate;
    private readonly ITriggerPromptService _prompt;
    private readonly ITriggerClock _clock;
    private readonly TriggerPromptManager<CompiledTrigger, Document> _prompts;
    private readonly TriggerRunExecutor _executor;
    private readonly TriggerRunQueue _queue;
    private readonly TriggerScheduler _scheduler;
    private readonly ILogger<DiagnosticTriggerCoordinator> _logger;
    private bool _started;
    private bool _disposed;

    /// <summary>Creates the coordinator and its scheduling, prompting and execution collaborators.</summary>
    public DiagnosticTriggerCoordinator(
        TriggerConfigurationService configuration,
        IDocumentLifecycleOccurrenceSource lifecycle,
        IRevitIdlingScheduler idlingScheduler,
        IDocumentProvider documents,
        IDiagnosticService diagnosticService,
        IDiagnosticCatalog diagnosticCatalog,
        IPreviewMode previewMode,
        IPreviewFeaturesMode previewFeaturesMode,
        IDiagnosticRunGate runGate,
        ITriggerPromptService prompt,
        TriggerReportExporter reportExporter,
        ITriggerClock clock,
        ILoggerFactory loggerFactory,
        ILogger<DiagnosticTriggerCoordinator> logger)
        : this(
            configuration,
            lifecycle,
            new RevitIdlingTriggerContinuationScheduler(idlingScheduler),
            documents,
            diagnosticService,
            diagnosticCatalog,
            previewMode,
            previewFeaturesMode,
            runGate,
            prompt,
            reportExporter,
            clock,
            loggerFactory,
            logger)
    {
    }

    private DiagnosticTriggerCoordinator(
        TriggerConfigurationService configuration,
        IDocumentLifecycleOccurrenceSource lifecycle,
        ITriggerContinuationScheduler idlingScheduler,
        IDocumentProvider documents,
        IDiagnosticService diagnosticService,
        IDiagnosticCatalog diagnosticCatalog,
        IPreviewMode previewMode,
        IPreviewFeaturesMode previewFeaturesMode,
        IDiagnosticRunGate runGate,
        ITriggerPromptService prompt,
        TriggerReportExporter reportExporter,
        ITriggerClock clock,
        ILoggerFactory loggerFactory,
        ILogger<DiagnosticTriggerCoordinator> logger)
    {
        _configuration = configuration;
        _lifecycle = lifecycle;
        _documents = documents;
        _previewFeaturesMode = previewFeaturesMode;
        _runGate = runGate;
        _prompt = prompt;
        _clock = clock;
        _logger = logger;

        _prompts = new TriggerPromptManager<CompiledTrigger, Document>(
            prompt,
            clock,
            () => !_disposed && previewFeaturesMode.IsEnabled,
            IsTriggerActive,
            HandlePromptChoice,
            ScheduleTimer,
            trigger => trigger.Key,
            trigger => trigger.Name,
            trigger => trigger.Snooze,
            TriggerWorkKey.CreateDocument,
            document => document.Title,
            document => document.IsValidObject,
            idlingScheduler,
            loggerFactory.CreateLogger<TriggerPromptManager<CompiledTrigger, Document>>());
        _executor = new TriggerRunExecutor(
            diagnosticService,
            diagnosticCatalog,
            previewMode,
            reportExporter,
            loggerFactory.CreateLogger<TriggerRunExecutor>());
        _queue = new TriggerRunQueue(
            idlingScheduler,
            runGate,
            _executor,
            clock,
            () => !_disposed && previewFeaturesMode.IsEnabled,
            loggerFactory.CreateLogger<TriggerRunQueue>());
        _scheduler = new TriggerScheduler(
            configuration,
            idlingScheduler,
            documents,
            previewFeaturesMode,
            _prompts,
            clock,
            HandleTriggerOccurrence,
            loggerFactory.CreateLogger<TriggerScheduler>());
    }

    /// <summary>Creates the coordinator with null loggers for the collaborators in tests.</summary>
    internal DiagnosticTriggerCoordinator(
        TriggerConfigurationService configuration,
        IDocumentLifecycleOccurrenceSource lifecycle,
        ITriggerContinuationScheduler idlingScheduler,
        IDocumentProvider documents,
        IDiagnosticService diagnosticService,
        IDiagnosticCatalog diagnosticCatalog,
        IPreviewMode previewMode,
        IPreviewFeaturesMode previewFeaturesMode,
        IDiagnosticRunGate runGate,
        ITriggerPromptService prompt,
        TriggerReportExporter reportExporter,
        ILogger<DiagnosticTriggerCoordinator> logger)
        : this(
            configuration,
            lifecycle,
            idlingScheduler,
            documents,
            diagnosticService,
            diagnosticCatalog,
            previewMode,
            previewFeaturesMode,
            runGate,
            prompt,
            reportExporter,
            new SystemTriggerClock(),
            NullLoggerFactory.Instance,
            logger)
    {
    }

    /// <inheritdoc />
    public void Start()
    {
        if (_started || _disposed) return;
        _started = true;
        _scheduler.Start();
        _lifecycle.Occurred += OnLifecycleOccurrence;
        _configuration.Changed += OnConfigurationChanged;
        _previewFeaturesMode.Changed += OnPreviewModeChanged;

        if (_previewFeaturesMode.IsEnabled) _scheduler.ScheduleRebuild(includeMissed: true);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _lifecycle.Occurred -= OnLifecycleOccurrence;
        _configuration.Changed -= OnConfigurationChanged;
        _previewFeaturesMode.Changed -= OnPreviewModeChanged;
        _scheduler.Dispose();
        _prompts.CancelActivePrompts();
        _prompts.ClearRetries();
        _queue.Dispose();
    }

    private void OnConfigurationChanged(object? sender, EventArgs args)
    {
        if (!_disposed) _scheduler.ScheduleRebuild(includeMissed: false);
    }

    private void OnPreviewModeChanged(object? sender, EventArgs args)
    {
        if (_disposed) return;
        if (!_previewFeaturesMode.IsEnabled)
        {
            _prompts.CancelActivePrompts();
            _scheduler.Disable();
            _queue.Clear();
            return;
        }

        _scheduler.ScheduleRebuild(includeMissed: false);
    }

    private void OnLifecycleOccurrence(DocumentLifecycleOccurrence lifecycleOccurrence)
    {
        if (_disposed || !_started || !_previewFeaturesMode.IsEnabled) return;
        Document? document = _documents.FindDocument(lifecycleOccurrence.DocumentTitle);
        if (document is null || !document.IsValidObject)
        {
            _logger.LogWarning(
                "Document lifecycle event {LifecycleOccurrenceType} for document '{DocumentTitle}' was ignored because no matching open document was found",
                lifecycleOccurrence.Type,
                lifecycleOccurrence.DocumentTitle);
            return;
        }

        if (lifecycleOccurrence.Type == DocumentLifecycleOccurrenceType.Closing)
        {
            HandleClosing(document);
            return;
        }

        string sourceType = lifecycleOccurrence.Type switch
        {
            DocumentLifecycleOccurrenceType.Opened => TriggerSourceTypes.DocumentOpened,
            DocumentLifecycleOccurrenceType.Saved => TriggerSourceTypes.DocumentSaved,
            DocumentLifecycleOccurrenceType.Synchronized => TriggerSourceTypes.DocumentSynchronized,
            _ => string.Empty,
        };
        if (sourceType.Length == 0) return;

        DateTimeOffset now = lifecycleOccurrence.OccurredAt;
        foreach (CompiledTrigger trigger in EvaluateEventTriggers(sourceType))
            HandleTriggerOccurrence(trigger, document, now);

        if (lifecycleOccurrence.Type == DocumentLifecycleOccurrenceType.Opened) _scheduler.ScheduleDeferredFlush();
    }

    private void HandleClosing(Document document)
    {
        if (!document.IsValidObject) return;
        DateTimeOffset now = _clock.Now;
        IReadOnlyList<CompiledTrigger> triggers =
            EvaluateEventTriggers(TriggerSourceTypes.DocumentClosing);
        if (triggers.Count == 0) return;

        using IDisposable? closingLease = _runGate.TryEnter();
        if (closingLease is null)
        {
            _logger.LogWarning(
                "Closing triggers were skipped because another diagnostic run is active for {DocumentTitle}",
                document.Title);
            return;
        }

        List<CompiledTrigger> eligible = [];
        foreach (CompiledTrigger trigger in triggers)
        {
            if (!IsEligible(trigger, document, now)) continue;
            if (_prompts.HasPendingPrompt(trigger, document)) continue;
            eligible.Add(trigger);
        }

        List<CompiledTrigger> asked = [.. eligible.Where(trigger => trigger.AskBeforeRun)];
        TriggerPromptChoice choice = TriggerPromptChoice.Skip;
        if (asked.Count > 0)
        {
            try
            {
                choice = _prompt.AskModal(new TriggerPromptRequest(
                    document.Title,
                    asked.Select(trigger => trigger.Name),
                    allowLater: false));
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to ask for closing triggers of {DocumentTitle}", document.Title);
                choice = TriggerPromptChoice.Skip;
            }
        }

        foreach (CompiledTrigger trigger in eligible)
        {
            if (trigger.AskBeforeRun && choice != TriggerPromptChoice.Run) continue;
            ExecuteWorkItem(trigger, document, now, skipOnDemand: true);
        }
    }

    private IReadOnlyList<CompiledTrigger> EvaluateEventTriggers(string sourceType) =>
        [
            .. _configuration.GetTriggers().Where(trigger =>
                DiagnosticTriggerMatcher.TryMatchEvent(trigger.When, trigger.Sources, sourceType)),
        ];

    private bool IsEligible(CompiledTrigger trigger, Document document, DateTimeOffset now) =>
        (trigger.Window is not { } window || window.Contains(now)) && MatchesDocument(trigger, document);

    private void HandleTriggerOccurrence(CompiledTrigger trigger, Document document, DateTimeOffset now)
    {
        if (!IsEligible(trigger, document, now)) return;
        if (trigger.AskBeforeRun)
        {
            if (_prompts.HasPendingPrompt(trigger, document)) return;
            _prompts.Prompt(trigger, document);
            return;
        }

        Enqueue(trigger, document);
    }

    private bool MatchesDocument(CompiledTrigger trigger, Document document)
    {
        if (trigger.DocumentFilter is null) return true;
        try
        {
            return trigger.DocumentFilter(document);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "The document filter of trigger '{TriggerName}' failed; the trigger was skipped",
                trigger.Name);
            return false;
        }
    }

    private void HandlePromptChoice(
        IReadOnlyList<CompiledTrigger> triggers, Document document, TriggerPromptChoice choice)
    {
        foreach (CompiledTrigger trigger in triggers)
        {
            string key = TriggerWorkKey.Create(trigger, document);
            switch (choice)
            {
                case TriggerPromptChoice.Run:
                    _prompts.CancelRetry(key);
                    Enqueue(trigger, document);
                    break;
                case TriggerPromptChoice.Later:
                    _prompts.ScheduleRetry(trigger, document, _clock.Now + trigger.Snooze);
                    break;
                case TriggerPromptChoice.Skip:
                    _prompts.CancelRetry(key);
                    break;
            }
        }
    }

    private void Enqueue(CompiledTrigger trigger, Document document)
    {
        if (_disposed || !_previewFeaturesMode.IsEnabled || !document.IsValidObject) return;
        if (!IsTriggerActive(trigger)) return;
        _queue.Enqueue(TriggerWorkKey.Create(trigger, document), trigger, document);
    }

    private void ExecuteWorkItem(
        CompiledTrigger trigger, Document document, DateTimeOffset now, bool skipOnDemand)
    {
        if (_disposed || !_previewFeaturesMode.IsEnabled || !document.IsValidObject) return;
        _executor.Execute(trigger, document, now, skipOnDemand);
    }

    private bool IsTriggerActive(CompiledTrigger trigger) =>
        _configuration.GetTriggers().Any(candidate =>
            string.Equals(candidate.Key, trigger.Key, StringComparison.Ordinal));

    private void ScheduleTimer() => _scheduler.RefreshTimer();
}
