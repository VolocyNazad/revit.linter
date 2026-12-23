using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class DiagnosticTriggerMatcherTests
{
    private static readonly CompiledTriggerSource Saved = new("documentSaved", null, false);
    private static readonly CompiledTriggerSource Synchronized = new("documentSynchronized", null, false);
    private static readonly CompiledTriggerSource Time = new(
        "time", TimeTriggerSchedule.TryCreate(new TriggerSourceConfiguration { Type = "time", Interval = "10m" }, DateTimeOffset.Now)!, false);

    [Fact]
    public void Any_mode_matches_when_the_event_source_is_present()
    {
        CompiledTriggerCondition any = Any(Source(0), Source(1));
        Assert.True(DiagnosticTriggerMatcher.TryMatchEvent(any, [Saved, Time], "documentSaved"));
        Assert.False(DiagnosticTriggerMatcher.TryMatchEvent(any, [Saved, Time], "documentSynchronized"));
    }

    [Fact]
    public void All_mode_never_combines_a_time_source_with_an_event_source()
    {
        CompiledTriggerCondition all = All(Source(0), Source(1));
        Assert.False(DiagnosticTriggerMatcher.TryMatchEvent(all, [Saved, Time], "documentSaved"));
        Assert.False(DiagnosticTriggerMatcher.TryMatchEvent(
            All(Source(0), Source(1)), [Saved, Synchronized], "documentSaved"));
        Assert.False(DiagnosticTriggerMatcher.TryMatchTime(
            all, [Saved, Time], index => index == 1));
    }

    [Fact]
    public void Time_tick_matches_any_due_time_source_or_all_due_time_sources()
    {
        Assert.True(DiagnosticTriggerMatcher.TryMatchTime(
            Any(Source(0)), [Time], _ => true));
        Assert.False(DiagnosticTriggerMatcher.TryMatchTime(
            Any(Source(0)), [Time], _ => false));

        Assert.True(DiagnosticTriggerMatcher.TryMatchTime(
            All(Source(0), Source(1)), [Time, Time], _ => true));
        Assert.False(DiagnosticTriggerMatcher.TryMatchTime(
            All(Source(0), Source(1)), [Time, Time], index => index == 0));
        Assert.False(DiagnosticTriggerMatcher.TryMatchTime(
            All(Source(0), Source(1)), [Saved, Time], index => index == 1));
    }

    [Fact]
    public void Nested_groups_are_evaluated_at_the_single_event_or_time_moment()
    {
        CompiledTriggerCondition when = Any(
            All(Source(0), Source(1)),
            Source(2));

        Assert.True(DiagnosticTriggerMatcher.TryMatchEvent(
            when, [Saved, Time, Synchronized], "documentSynchronized"));
        Assert.False(DiagnosticTriggerMatcher.TryMatchEvent(
            when, [Saved, Time, Synchronized], "documentSaved"));
        Assert.False(DiagnosticTriggerMatcher.TryMatchTime(
            when, [Saved, Time, Synchronized], _ => true));
    }

    [Fact]
    public void Queue_coalesces_pending_keys_and_releases_them_after_completion()
    {
        TriggerWorkQueue<string> queue = new();

        Assert.True(queue.TryEnqueue("trigger|doc", "first"));
        Assert.False(queue.TryEnqueue("TRIGGER|DOC", "duplicate"));
        Assert.True(queue.TryEnqueue("other|doc", "second"));
        Assert.Equal(2, queue.Count);
        Assert.Equal("first", queue.Peek());

        queue.CompleteFirst();
        Assert.Equal("second", queue.Peek());
        Assert.True(queue.TryEnqueue("trigger|doc", "again"));

        queue.Clear();
        Assert.Equal(0, queue.Count);
        Assert.Null(queue.Peek());
    }

    private static CompiledTriggerCondition Any(params CompiledTriggerCondition[] children) =>
        CompiledTriggerCondition.Group(TriggerWhenMode.Any, children);

    private static CompiledTriggerCondition All(params CompiledTriggerCondition[] children) =>
        CompiledTriggerCondition.Group(TriggerWhenMode.All, children);

    private static CompiledTriggerCondition Source(int index) => CompiledTriggerCondition.Source(index);
}
