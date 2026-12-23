using Microsoft.Extensions.Logging;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Shows trigger confirmation prompts and keeps their snoozed retries.</summary>
internal sealed class TriggerPromptManager<TTrigger, TDocument>(
    ITriggerPromptService prompt,
    ITriggerClock clock,
    Func<bool> isEnabled,
    Func<TTrigger, bool> isTriggerActive,
    Action<IReadOnlyList<TTrigger>, TDocument, TriggerPromptChoice> handleChoice,
    Action scheduleTimer,
    Func<TTrigger, string> triggerKey,
    Func<TTrigger, string> triggerName,
    Func<TTrigger, TimeSpan> triggerSnooze,
    Func<TDocument, string> documentKey,
    Func<TDocument, string> documentTitle,
    Func<TDocument, bool> isValidDocument,
    ITriggerContinuationScheduler continuationScheduler,
    ILogger<TriggerPromptManager<TTrigger, TDocument>> logger)
    where TDocument : class
{
    private readonly Lock _sync = new();
    private readonly DiagnosticTriggerRetryTable<(TTrigger Trigger, TDocument Document)> _retries = new();
    private readonly Dictionary<string, ActivePrompt> _activePrompts = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the earliest due time of the pending retries, or <see langword="null"/> when none is pending.</summary>
    public DateTimeOffset? NextDue
    {
        get
        {
            lock (_sync) return _retries.NextDue;
        }
    }

    /// <summary>Enables or disables retries; disabling drops every pending retry.</summary>
    /// <param name="enabled">Whether retries are allowed.</param>
    public void SetRetriesEnabled(bool enabled)
    {
        lock (_sync) _retries.SetEnabled(enabled);
    }

    /// <summary>Enables retries and keeps the pending retries of the active triggers.</summary>
    /// <param name="triggers">The active triggers of the current configuration.</param>
    public void UpdateRetries(IReadOnlyCollection<TTrigger> triggers)
    {
        lock (_sync)
        {
            _retries.SetEnabled(true);
            _retries.Retain(payload =>
                triggers.Any(candidate => string.Equals(triggerKey(candidate), triggerKey(payload.Trigger), StringComparison.Ordinal)));
        }
    }

    /// <summary>Drops every pending retry without changing the enabled state.</summary>
    public void ClearRetries()
    {
        lock (_sync) _retries.Clear();
    }

    /// <summary>Determines whether the trigger or its document has an open prompt or a pending retry.</summary>
    /// <param name="trigger">The trigger to check.</param>
    /// <param name="document">The document the trigger applies to.</param>
    public bool HasPendingPrompt(TTrigger trigger, TDocument document)
    {
        string key = WorkKey(trigger, document);
        string keyOfDocument = documentKey(document);
        lock (_sync)
        {
            if (_retries.HasPending(key)) return true;
            return _activePrompts.TryGetValue(keyOfDocument, out ActivePrompt? active)
                && active.TriggerKeys.Contains(triggerKey(trigger));
        }
    }

    /// <summary>Removes and returns the retries due at the current moment.</summary>
    /// <param name="now">The current local moment.</param>
    public IReadOnlyList<(TTrigger Trigger, TDocument Document)> TakeDueRetries(DateTimeOffset now)
    {
        lock (_sync) return [.. _retries.TakeDue(now)];
    }

    /// <summary>Starts or extends the confirmation prompt of the document for the trigger.</summary>
    /// <param name="trigger">The trigger that wants to run.</param>
    /// <param name="document">The document the trigger applies to.</param>
    public void Prompt(TTrigger trigger, TDocument document)
    {
        string key = WorkKey(trigger, document);
        string keyOfDocument = documentKey(document);
        string keyOfTrigger = triggerKey(trigger);
        ActivePrompt? promptToStart = null;
        lock (_sync)
        {
            if (!isEnabled() || _retries.HasPending(key)) return;

            if (_activePrompts.TryGetValue(keyOfDocument, out ActivePrompt? active))
            {
                if (!active.TriggerKeys.Add(keyOfTrigger)) return;
                active.Triggers.Add(trigger);
                active.Request.AddTrigger(triggerName(trigger));
                return;
            }

            CancellationTokenSource cancellation = new();
            string title = documentTitle(document);
            TriggerPromptRequest request = new(title, [triggerName(trigger)]);
            active = new ActivePrompt(document, keyOfDocument, title, request, cancellation);
            active.TriggerKeys.Add(keyOfTrigger);
            active.Triggers.Add(trigger);
            _activePrompts.Add(keyOfDocument, active);
            promptToStart = active;
        }

        if (promptToStart is not null) _ = PromptAsync(promptToStart);
    }

    /// <summary>Schedules a retry of the trigger for the document.</summary>
    /// <param name="trigger">The trigger to retry.</param>
    /// <param name="document">The document the trigger applies to.</param>
    /// <param name="dueAt">The moment the retry becomes due.</param>
    public void ScheduleRetry(TTrigger trigger, TDocument document, DateTimeOffset dueAt)
    {
        if (!isEnabled() || !isTriggerActive(trigger)) return;

        string key = WorkKey(trigger, document);
        bool scheduled;
        lock (_sync)
        {
            scheduled = _retries.Schedule(key, (trigger, document), dueAt);
        }

        if (scheduled) scheduleTimer();
    }

    /// <summary>Removes the pending retry of one trigger and document pair.</summary>
    /// <param name="key">The coalescing key of the trigger and document pair.</param>
    public void CancelRetry(string key)
    {
        lock (_sync) _retries.Cancel(key);
        scheduleTimer();
    }

    /// <summary>Cancels every open prompt.</summary>
    public void CancelActivePrompts()
    {
        List<CancellationTokenSource> prompts;
        lock (_sync)
        {
            prompts = [.. _activePrompts.Values.Select(active => active.Cancellation)];
            _activePrompts.Clear();
        }

        foreach (CancellationTokenSource promptSource in prompts) CancelPrompt(promptSource);
    }

    private async Task PromptAsync(ActivePrompt active)
    {
        try
        {
            if (!isValidDocument(active.Document)) return;
            TimeSpan timeout;
            lock (_sync)
            {
                timeout = active.Triggers.Count == 0
                    ? TimeSpan.FromMinutes(15)
                    : active.Triggers.Min(triggerSnooze);
            }

            Task<TriggerPromptChoice> promptTask = prompt.AskAsync(active.Request, active.Cancellation.Token);
            using CancellationTokenSource delayCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(active.Cancellation.Token);
            Task delay = Task.Delay(timeout, delayCancellation.Token);
            Task completed = await Task.WhenAny(promptTask, delay).ConfigureAwait(false);
#pragma warning disable S6966 // CancellationTokenSource.CancelAsync is unavailable in .NET Framework 4.8.
            delayCancellation.Cancel();
#pragma warning restore S6966

            if (active.Cancellation.IsCancellationRequested) return;

            if (completed == promptTask)
            {
                TriggerPromptChoice choice = await ReadChoiceAsync(promptTask).ConfigureAwait(false);
                await RunOnRevitThreadAsync(() => CompletePromptChoice(active, choice)).ConfigureAwait(false);
                return;
            }

            CancelPrompt(active.Cancellation);
            _ = ObservePromptAsync(promptTask);
            await RunOnRevitThreadAsync(() => CompletePromptTimeout(active, timeout)).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to ask for triggers of {DocumentTitle}", active.DocumentTitle);
        }
        finally
        {
            RemoveActivePrompt(active.DocumentKey, active);
            active.Cancellation.Dispose();
        }
    }

    private void CompletePromptChoice(ActivePrompt active, TriggerPromptChoice choice)
    {
        List<TTrigger> triggers = RemoveActivePrompt(active.DocumentKey, active);
        logger.LogInformation(
            "Trigger prompt for {DocumentTitle} was answered with {Choice} for {TriggerNames}",
            active.DocumentTitle,
            choice,
            FormatTriggerNames(triggers));
        handleChoice(triggers, active.Document, choice);
    }

    private void CompletePromptTimeout(ActivePrompt active, TimeSpan timeout)
    {
        List<TTrigger> triggered = RemoveActivePrompt(active.DocumentKey, active);
        logger.LogInformation(
            "Trigger prompt for {DocumentTitle} timed out after {Snooze}; scheduling retries for {TriggerNames}",
            active.DocumentTitle,
            timeout,
            FormatTriggerNames(triggered));
        DateTimeOffset retryAt = clock.Now;
        foreach (TTrigger trigger in triggered)
            ScheduleRetry(trigger, active.Document, retryAt + triggerSnooze(trigger));
    }

    private async Task RunOnRevitThreadAsync(Action action)
    {
        try
        {
            await continuationScheduler.RunAsync(action).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // The Revit scheduler was disposed before the continuation could run.
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to continue trigger prompt processing");
        }
    }

    private string WorkKey(TTrigger trigger, TDocument document) =>
        $"{triggerKey(trigger)}|{documentKey(document)}";

    private string FormatTriggerNames(IReadOnlyList<TTrigger> triggers) =>
        string.Join(", ", triggers.Select(triggerName));

    private static async Task ObservePromptAsync(Task<TriggerPromptChoice> promptTask)
    {
        try
        {
            await promptTask;
        }
        catch (Exception)
        {
            // The prompt was closed because the request timed out; its answer is no longer used.
        }
    }

    private static async Task<TriggerPromptChoice> ReadChoiceAsync(Task<TriggerPromptChoice> promptTask)
    {
        try
        {
            return await promptTask;
        }
        catch (OperationCanceledException)
        {
            return TriggerPromptChoice.Skip;
        }
        catch (Exception)
        {
            return TriggerPromptChoice.Skip;
        }
    }

    private List<TTrigger> RemoveActivePrompt(string keyOfDocument, ActivePrompt active)
    {
        lock (_sync)
        {
            List<TTrigger> triggers = [.. active.Triggers];
            if (_activePrompts.TryGetValue(keyOfDocument, out ActivePrompt? current)
                && ReferenceEquals(current, active))
                _activePrompts.Remove(keyOfDocument);
            return triggers;
        }
    }

    private static void CancelPrompt(CancellationTokenSource promptSource)
    {
        try
        {
            promptSource.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The prompt already finished and disposed its token.
        }
    }

    private sealed class ActivePrompt(
        TDocument document,
        string documentKey,
        string documentTitle,
        TriggerPromptRequest request,
        CancellationTokenSource cancellation)
    {
        public TDocument Document { get; } = document;
        public string DocumentKey { get; } = documentKey;
        public string DocumentTitle { get; } = documentTitle;
        public TriggerPromptRequest Request { get; } = request;
        public CancellationTokenSource Cancellation { get; } = cancellation;
        public List<TTrigger> Triggers { get; } = [];
        public HashSet<string> TriggerKeys { get; } = new(StringComparer.Ordinal);
    }
}
