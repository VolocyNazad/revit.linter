using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Schedules local time triggers, snoozed retries and deferred runs.</summary>
internal sealed class TriggerScheduler(
    TriggerConfigurationService configuration,
    ITriggerContinuationScheduler idlingScheduler,
    IDocumentProvider documents,
    IPreviewFeaturesMode previewFeaturesMode,
    TriggerPromptManager<CompiledTrigger, Document> prompts,
    ITriggerClock clock,
    Action<CompiledTrigger, Document, DateTimeOffset> onOccurrence,
    ILogger<TriggerScheduler> logger) : IDisposable
{
    private readonly Lock _sync = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TriggerTimeScheduleTable _timeSchedules = new();
    private readonly Dictionary<string, DateTimeOffset?> _deferredTimeTriggers = new(StringComparer.Ordinal);
    private Timer? _timer;
    private bool _started;
    private bool _disposed;

    /// <summary>Creates the timer used to wake up the idle scheduler.</summary>
    public void Start()
    {
        lock (_sync)
        {
            if (_started || _disposed) return;
            _started = true;
            _timer = new Timer(OnTimerElapsed, null, Timeout.Infinite, Timeout.Infinite);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _timeSchedules.Clear();
            _deferredTimeTriggers.Clear();
            _timer?.Dispose();
            _timer = null;
        }

        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    /// <summary>Schedules a rebuild of the active schedules on the next idle step.</summary>
    /// <param name="includeMissed">Whether due time-of-day sources with <c>runMissed</c> run immediately.</param>
    public void ScheduleRebuild(bool includeMissed)
    {
        if (_disposed) return;
        try
        {
            _ = idlingScheduler.RunAsync(() => RebuildSchedules(includeMissed), _lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The scheduler is shutting down; no further rebuild is scheduled.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to schedule the trigger configuration reload");
        }
    }

    /// <summary>Stops every schedule and drops pending retries and deferred runs.</summary>
    public void Disable()
    {
        prompts.SetRetriesEnabled(false);
        lock (_sync)
        {
            _timeSchedules.Clear();
            _deferredTimeTriggers.Clear();
            _timer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Arms the timer for the earliest scheduled time or retry.</summary>
    public void RefreshTimer()
    {
        DateTimeOffset? retryDue = prompts.NextDue;
        lock (_sync)
        {
            if (_disposed || _timer is null)
                return;
            if (!_started || !previewFeaturesMode.IsEnabled)
            {
                _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                return;
            }

            DateTimeOffset? nearest = new[] { _timeSchedules.NextDue, retryDue }
                .Where(due => due is not null)
                .Min();

            if (nearest is null)
            {
                _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                return;
            }

            TimeSpan delay = nearest.Value - clock.Now;
            if (delay < TimeSpan.FromMilliseconds(1)) delay = TimeSpan.FromMilliseconds(1);
            _timer.Change(delay, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>Flushes deferred time runs after a document opens.</summary>
    public void ScheduleDeferredFlush()
    {
        lock (_sync)
        {
            if (_deferredTimeTriggers.Count == 0) return;
        }

        try
        {
            _ = idlingScheduler.RunAsync(FlushDeferredTimeTriggers, _lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The scheduler is shutting down; no further deferred run is scheduled.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to schedule the deferred trigger time runs");
        }
    }

    private void RebuildSchedules(bool includeMissed)
    {
        if (_disposed || !_started) return;
        if (!previewFeaturesMode.IsEnabled)
        {
            Disable();
            return;
        }

        DateTimeOffset now = clock.Now;
        IReadOnlyList<CompiledTrigger> triggers = configuration.GetTriggers();
        prompts.UpdateRetries(triggers);
        lock (_sync)
        {
            _deferredTimeTriggers.Clear();
            _timeSchedules.Reset(
                triggers.Select(trigger => new ScheduledTrigger(trigger.Key, trigger.When, trigger.Sources)),
                now,
                includeMissed);
        }

        RefreshTimer();
    }

    private void OnTimerElapsed(object? state)
    {
        if (_disposed || !_started) return;
        try
        {
            _ = idlingScheduler.RunAsync(ProcessDue, _lifetime.Token);
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The scheduler is shutting down; no further timer work is scheduled.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to schedule the trigger timer work");
            RefreshTimer();
        }
    }

    private void ProcessDue()
    {
        if (_disposed || !_started || !previewFeaturesMode.IsEnabled) return;
        DateTimeOffset now = clock.Now;

        foreach ((CompiledTrigger trigger, Document document) in prompts.TakeDueRetries(now))
        {
            if (!document.IsValidObject) continue;
            prompts.Prompt(trigger, document);
        }

        List<string> dueKeys;
        lock (_sync)
        {
            dueKeys = [.. _timeSchedules.GetDueTriggers(now)];
        }

        foreach (string key in dueKeys)
        {
            CompiledTrigger? trigger = configuration.GetTriggers()
                .FirstOrDefault(candidate => string.Equals(candidate.Key, key, StringComparison.Ordinal));
            if (trigger is null) continue;

            Document? document = documents.ActiveDocument;
            DateTimeOffset? catchUpDeadline;
            lock (_sync)
            {
                catchUpDeadline = _timeSchedules.GetCatchUpDeadline(key, now);
                _timeSchedules.Advance(key, now);
            }
            if (document is null || !document.IsValidObject)
            {
                lock (_sync) _deferredTimeTriggers[trigger.Key] = catchUpDeadline;
                logger.LogInformation(
                    "Trigger '{TriggerName}' deferred its time run because no active document is open",
                    trigger.Name);
                continue;
            }

            onOccurrence(trigger, document, now);
        }

        RefreshTimer();
    }

    private void FlushDeferredTimeTriggers()
    {
        if (_disposed || !_started || !previewFeaturesMode.IsEnabled) return;
        List<KeyValuePair<string, DateTimeOffset?>> deferred;
        lock (_sync)
        {
            deferred = [.. _deferredTimeTriggers];
        }

        if (deferred.Count == 0) return;
        Document? document = documents.ActiveDocument;
        if (document is null || !document.IsValidObject) return;

        DateTimeOffset now = clock.Now;
        foreach (KeyValuePair<string, DateTimeOffset?> entry in deferred)
        {
            string key = entry.Key;
            DateTimeOffset? deadline = entry.Value;
            CompiledTrigger? trigger = configuration.GetTriggers()
                .FirstOrDefault(candidate => string.Equals(candidate.Key, key, StringComparison.Ordinal));
            lock (_sync) _deferredTimeTriggers.Remove(key);
            if (trigger is null || deadline is { } limit && now >= limit) continue;
            onOccurrence(trigger, document, now);
        }
    }
}
