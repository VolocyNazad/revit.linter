using Revit.Linter.Diagnostic.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class DiagnosticRunGateTests
{
    [Fact]
    public void Manual_run_blocks_a_trigger_until_its_lease_is_released()
    {
        DiagnosticRunGate gate = new();

        IDisposable lease = gate.Enter();

        Assert.True(gate.IsBusy);
        Assert.Null(gate.TryEnter());

        lease.Dispose();
        lease.Dispose();

        Assert.False(gate.IsBusy);
        using IDisposable? triggerLease = gate.TryEnter();
        Assert.NotNull(triggerLease);
        Assert.True(gate.IsBusy);
    }

    [Fact]
    public void Nested_owners_keep_the_gate_busy_until_every_lease_is_disposed()
    {
        DiagnosticRunGate gate = new();

        IDisposable outer = gate.Enter();
        IDisposable inner = gate.Enter();

        Assert.True(gate.IsBusy);
        outer.Dispose();
        Assert.True(gate.IsBusy);
        inner.Dispose();
        Assert.False(gate.IsBusy);
    }

    [Fact]
    public void Trigger_lease_keeps_other_triggered_runs_out_until_released()
    {
        DiagnosticRunGate gate = new();

        using (IDisposable? lease = gate.TryEnter())
        {
            Assert.NotNull(lease);
            Assert.Null(gate.TryEnter());
        }

        Assert.False(gate.IsBusy);
    }

    [Fact]
    public void Released_fires_only_when_the_last_lease_is_disposed_and_the_gate_is_free()
    {
        DiagnosticRunGate gate = new();
        int releases = 0;
        bool freeInHandler = false;
        gate.Released += (_, _) =>
        {
            releases++;
            freeInHandler = !gate.IsBusy;
        };

        IDisposable outer = gate.Enter();
        IDisposable inner = gate.Enter();
        outer.Dispose();
        Assert.Equal(0, releases);

        inner.Dispose();
        Assert.Equal(1, releases);
        Assert.True(freeInHandler);

        inner.Dispose();
        Assert.Equal(1, releases);
    }
}
