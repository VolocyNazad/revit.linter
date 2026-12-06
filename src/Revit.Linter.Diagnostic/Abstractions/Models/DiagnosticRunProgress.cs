namespace Revit.Linter.Diagnostic.Abstractions.Models;

/// <summary>Describes how far a stepped diagnostic run has come.</summary>
/// <param name="CompletedSteps">The number of steps that finished.</param>
/// <param name="TotalSteps">The number of steps the run plans.</param>
/// <param name="NextDiagnosticCode">
/// The code of the diagnostic the next step runs, or <see langword="null"/> when the next step collects the
/// elements or no step remains.
/// </param>
/// <remarks>
/// A step covers one diagnostic or the element collection. The counters therefore do not equal the number of
/// findings, and a step can finish without running a diagnostic when its filter or the ignore list skips it.
/// </remarks>
public sealed record DiagnosticRunProgress(int CompletedSteps, int TotalSteps, string? NextDiagnosticCode)
{
    /// <summary>Gets how much of the run has finished, as a value from 0 to 1.</summary>
    public double Fraction => TotalSteps <= 0 ? 1d : (double)CompletedSteps / TotalSteps;

    /// <summary>Gets whether every planned step has finished.</summary>
    public bool IsComplete => CompletedSteps >= TotalSteps;
}
