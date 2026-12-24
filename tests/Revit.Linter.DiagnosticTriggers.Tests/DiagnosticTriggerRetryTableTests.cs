using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class DiagnosticTriggerRetryTableTests
{
    [Fact]
    public void Disabling_drops_pending_retries_and_rejects_new_ones_until_reenabled()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        DiagnosticTriggerRetryTable<string> table = new();
        table.SetEnabled(true);
        Assert.True(table.Schedule("trigger|doc", "document", now.AddMinutes(15)));
        Assert.Equal(now.AddMinutes(15), table.NextDue);

        // The user turns the experimental features off while the document is open.
        table.SetEnabled(false);

        Assert.Null(table.NextDue);
        Assert.Empty(table.TakeDue(now.AddHours(1)));
        Assert.False(table.Schedule("trigger|doc", "late", now.AddMinutes(5)));

        // Turning the features on later must not resurrect the snooze from before the switch.
        table.SetEnabled(true);
        Assert.Null(table.NextDue);
        Assert.Empty(table.TakeDue(now.AddHours(1)));
    }

    [Fact]
    public void Scheduling_the_same_key_updates_the_payload_and_due_time()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        DiagnosticTriggerRetryTable<string> table = new();
        table.SetEnabled(true);

        table.Schedule("trigger|doc", "first", now.AddMinutes(10));
        table.Schedule("TRIGGER|DOC", "second", now.AddMinutes(20));

        Assert.Equal(now.AddMinutes(20), table.NextDue);
        Assert.Empty(table.TakeDue(now.AddMinutes(15)));
        Assert.Equal(["second"], table.TakeDue(now.AddMinutes(20)));
        Assert.Null(table.NextDue);
    }

    [Fact]
    public void HasPending_finds_retries_and_drops_them_when_disabled()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        DiagnosticTriggerRetryTable<string> table = new();
        table.SetEnabled(true);
        table.Schedule("trigger|doc", "payload", now.AddMinutes(15));

        Assert.True(table.HasPending("TRIGGER|DOC"));

        table.SetEnabled(false);

        Assert.False(table.HasPending("trigger|doc"));
    }

    [Fact]
    public void Retain_drops_only_the_retries_rejected_by_the_predicate()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        DiagnosticTriggerRetryTable<string> table = new();
        table.SetEnabled(true);
        table.Schedule("keep", "kept", now.AddMinutes(10));
        table.Schedule("drop", "dropped", now.AddMinutes(5));

        table.Retain(payload => payload == "kept");

        Assert.Equal(now.AddMinutes(10), table.NextDue);
        Assert.True(table.HasPending("keep"));
        Assert.False(table.HasPending("drop"));
        Assert.Equal(["kept"], table.TakeDue(now.AddMinutes(20)));
    }

    [Fact]
    public void Cancel_removes_one_pending_retry()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        DiagnosticTriggerRetryTable<string> table = new();
        table.SetEnabled(true);
        table.Schedule("first", "one", now.AddMinutes(10));
        table.Schedule("second", "two", now.AddMinutes(10));

        table.Cancel("first");

        Assert.Equal(["two"], table.TakeDue(now.AddMinutes(10)));
    }
}
