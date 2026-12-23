namespace Revit.Linter.Diagnostic.Abstractions.Services;

/// <summary>Coordinates manual, batch and triggered diagnostic runs.</summary>
/// <remarks>
/// A manual or batch run holds the gate for its whole duration; a triggered run tries to enter it on an
/// idle step and stays queued while another run is active. The gate counts nested or concurrent owners and
/// is empty when every owner has released its lease.
/// </remarks>
public interface IDiagnosticRunGate
{
    /// <summary>Gets whether any run currently holds the gate.</summary>
    bool IsBusy { get; }

    /// <summary>Occurs after the last active lease is released and the gate becomes free.</summary>
    event EventHandler? Released;

    /// <summary>Enters the gate for a run that must start; the returned lease releases it when disposed.</summary>
    IDisposable Enter();

    /// <summary>Enters the gate only when it is free.</summary>
    /// <returns>The lease that releases the gate, or <see langword="null"/> when another run is active.</returns>
    IDisposable? TryEnter();
}
