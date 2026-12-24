using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerPromptManagerTests
{
    [Fact]
    public async Task Prompt_choice_is_handled_on_the_revit_thread_scheduler()
    {
        Harness harness = new();
        PromptTrigger trigger = new("sync", "Sync", TimeSpan.FromMinutes(15));
        FakeDocument document = new("doc-key", "Project A");

        harness.Manager.Prompt(trigger, document);
        await WaitUntilAsync(() => harness.Prompt.CallCount == 1, TestContext.Current.CancellationToken);
        Assert.Equal("Project A", harness.Prompt.LastRequest!.DocumentTitle);
        Assert.Equal(["Sync"], harness.Prompt.LastRequest.GetTriggerNames());

        harness.Prompt.Answer(TriggerPromptChoice.Run);
        await WaitUntilAsync(() => harness.Scheduler.PendingCount == 1, TestContext.Current.CancellationToken);

        Assert.Empty(harness.Choices);
        harness.Scheduler.RunNext();

        ChoiceCall call = Assert.Single(harness.Choices);
        Assert.Equal(TriggerPromptChoice.Run, call.Choice);
        Assert.Same(document, call.Document);
        Assert.Equal(["sync"], call.Triggers.Select(item => item.Key));
        Assert.False(harness.Manager.HasPendingPrompt(trigger, document));
    }

    [Fact]
    public async Task Prompt_timeout_schedules_the_snooze_retry_on_the_revit_thread_scheduler()
    {
        Harness harness = new();
        PromptTrigger trigger = new("time", "Timer", TimeSpan.FromMilliseconds(50));
        FakeDocument document = new("doc-key", "Project A");

        harness.Manager.Prompt(trigger, document);
        await WaitUntilAsync(() => harness.Scheduler.PendingCount == 1, TestContext.Current.CancellationToken);

        Assert.Empty(harness.Choices);
        Assert.Null(harness.Manager.NextDue);
        harness.Scheduler.RunNext();

        Assert.Equal(harness.Clock.Now + trigger.Snooze, harness.Manager.NextDue);
        Assert.Equal(1, harness.TimerCalls);
        Assert.True(harness.Manager.HasPendingPrompt(trigger, document));
        Assert.Empty(harness.Choices);
    }

    [Fact]
    public async Task Cancelled_prompt_does_not_schedule_a_retry()
    {
        Harness harness = new();
        PromptTrigger trigger = new("time", "Timer", TimeSpan.FromMilliseconds(50));
        FakeDocument document = new("doc-key", "Project A");

        harness.Manager.Prompt(trigger, document);
        await WaitUntilAsync(() => harness.Prompt.CallCount == 1, TestContext.Current.CancellationToken);
        harness.Manager.CancelActivePrompts();
        await Task.Delay(120, TestContext.Current.CancellationToken);

        Assert.Equal(0, harness.Scheduler.PendingCount);
        Assert.Null(harness.Manager.NextDue);
        Assert.False(harness.Manager.HasPendingPrompt(trigger, document));
        Assert.Empty(harness.Choices);
    }

    [Fact]
    public async Task Two_triggers_for_one_document_share_one_prompt_and_one_choice()
    {
        Harness harness = new();
        PromptTrigger first = new("first", "First", TimeSpan.FromMinutes(15));
        PromptTrigger second = new("second", "Second", TimeSpan.FromMinutes(15));
        FakeDocument document = new("doc-key", "Project A");

        harness.Manager.Prompt(first, document);
        harness.Manager.Prompt(second, document);

        Assert.Equal(1, harness.Prompt.CallCount);
        Assert.Equal(["First", "Second"], harness.Prompt.LastRequest!.GetTriggerNames());
        harness.Prompt.Answer(TriggerPromptChoice.Run);
        await WaitUntilAsync(() => harness.Scheduler.PendingCount == 1, TestContext.Current.CancellationToken);
        harness.Scheduler.RunNext();

        ChoiceCall call = Assert.Single(harness.Choices);
        Assert.Equal(TriggerPromptChoice.Run, call.Choice);
        Assert.Equal(["first", "second"], call.Triggers.Select(item => item.Key));
    }

    [Fact]
    public async Task Immediately_answered_prompt_continues_on_the_revit_thread_scheduler()
    {
        Harness harness = new();
        harness.Prompt.ImmediateChoice = TriggerPromptChoice.Run;
        PromptTrigger trigger = new("sync", "Sync", TimeSpan.FromMinutes(15));
        FakeDocument document = new("doc-key", "Project A");

        harness.Manager.Prompt(trigger, document);
        await WaitUntilAsync(() => harness.Scheduler.PendingCount == 1, TestContext.Current.CancellationToken);

        Assert.Empty(harness.Choices);
        harness.Scheduler.RunNext();

        ChoiceCall call = Assert.Single(harness.Choices);
        Assert.Equal(TriggerPromptChoice.Run, call.Choice);
    }

    [Fact]
    public void Update_retries_preserves_retries_of_active_triggers_and_drops_removed_ones()
    {
        Harness harness = new();
        PromptTrigger trigger = new("sync", "Sync", TimeSpan.FromMinutes(15));
        FakeDocument document = new("doc-key", "Project A");
        DateTimeOffset due = harness.Clock.Now.AddMinutes(15);
        harness.Manager.ScheduleRetry(trigger, document, due);

        harness.Manager.UpdateRetries([new PromptTrigger("sync", "Sync renamed", TimeSpan.FromMinutes(30))]);

        Assert.Equal(due, harness.Manager.NextDue);

        harness.Manager.UpdateRetries([new PromptTrigger("other", "Other", TimeSpan.FromMinutes(15))]);

        Assert.Null(harness.Manager.NextDue);
        Assert.False(harness.Manager.HasPendingPrompt(trigger, document));
    }

    [Fact]
    public void Schedule_retry_ignores_an_inactive_trigger()
    {
        Harness harness = new();
        PromptTrigger trigger = new("sync", "Sync", TimeSpan.FromMinutes(15));
        FakeDocument document = new("doc-key", "Project A");
        harness.Active = false;

        harness.Manager.ScheduleRetry(trigger, document, harness.Clock.Now.AddMinutes(15));

        Assert.Null(harness.Manager.NextDue);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, CancellationToken cancellationToken)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow >= deadline) Assert.Fail("The prompt did not reach the expected state in time.");
            await Task.Delay(10, cancellationToken);
        }
    }

    private sealed record PromptTrigger(string Key, string Name, TimeSpan Snooze);

    private sealed record FakeDocument(string Key, string Title, bool IsValid = true);

    private sealed record ChoiceCall(
        IReadOnlyList<PromptTrigger> Triggers,
        FakeDocument Document,
        TriggerPromptChoice Choice);

    private sealed class Harness
    {
        public Harness()
        {
            Manager = new TriggerPromptManager<PromptTrigger, FakeDocument>(
                Prompt,
                Clock,
                () => Enabled,
                _ => Active,
                (triggers, document, choice) => Choices.Add(new ChoiceCall([.. triggers], document, choice)),
                () => TimerCalls++,
                trigger => trigger.Key,
                trigger => trigger.Name,
                trigger => trigger.Snooze,
                document => document.Key,
                document => document.Title,
                document => document.IsValid,
                Scheduler,
                NullLogger<TriggerPromptManager<PromptTrigger, FakeDocument>>.Instance);
            Manager.SetRetriesEnabled(true);
        }

        public FakeClock Clock { get; } = new();

        public FakeContinuationScheduler Scheduler { get; } = new();

        public FakePromptService Prompt { get; } = new();

        public TriggerPromptManager<PromptTrigger, FakeDocument> Manager { get; }

        public List<ChoiceCall> Choices { get; } = [];

        public int TimerCalls { get; private set; }

        public bool Enabled { get; set; } = true;

        public bool Active { get; set; } = true;
    }

    private sealed class FakeClock : ITriggerClock
    {
        public DateTimeOffset Now { get; } = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
    }

    private sealed class FakePromptService : ITriggerPromptService
    {
        private TaskCompletionSource<TriggerPromptChoice>? _pending;

        public int CallCount { get; private set; }

        public TriggerPromptRequest? LastRequest { get; private set; }

        public Task<TriggerPromptChoice> AskAsync(
            TriggerPromptRequest request, CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastRequest = request;
            if (ImmediateChoice is { } choice) return Task.FromResult(choice);
            TaskCompletionSource<TriggerPromptChoice> completion =
                new(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending = completion;
            cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
            return completion.Task;
        }

        public TriggerPromptChoice? ImmediateChoice { get; set; }

        public TriggerPromptChoice AskModal(TriggerPromptRequest request) => TriggerPromptChoice.Skip;

        public void Answer(TriggerPromptChoice choice) => _pending?.TrySetResult(choice);
    }

    private sealed class FakeContinuationScheduler : ITriggerContinuationScheduler
    {
        private readonly Queue<(Action Action, TaskCompletionSource<object?> Completion)> _actions = new();

        public int PendingCount => _actions.Count;

        public Task RunAsync(Action action, CancellationToken cancellationToken = default)
        {
            TaskCompletionSource<object?> completion =
                new(TaskCreationOptions.RunContinuationsAsynchronously);
            _actions.Enqueue((action, completion));
            return completion.Task;
        }

        public void RunNext()
        {
            (Action action, TaskCompletionSource<object?> completion) = _actions.Dequeue();
            try
            {
                action();
                completion.TrySetResult(null);
            }
            catch (Exception exception)
            {
                completion.TrySetException(exception);
            }
        }
    }
}
