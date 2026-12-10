namespace Revit.Linter.Diagnostic.Abstractions.Models;

/// <summary>Describes how far a stepped diagnostic run has come.</summary>
/// <param name="CompletedSteps">The number of steps that finished.</param>
/// <param name="TotalSteps">The number of steps the run plans.</param>
/// <param name="NextDiagnosticCode">
/// The code of the diagnostic the next step runs, or <see langword="null"/> when the next step collects the
/// elements or no step remains.
/// </param>
/// <param name="CurrentStepCompleted">
/// The number of elements the element diagnostic that runs now has visited, or 0 when no element step runs.
/// </param>
/// <param name="CurrentStepTotal">
/// The number of elements the element diagnostic that runs now checks, or 0 when no element step runs.
/// </param>
/// <param name="CompletedChecks">The number of diagnostics that finished, without the element collection step.</param>
/// <param name="TotalChecks">The number of diagnostics the run plans, without the element collection step.</param>
/// <remarks>
/// A step covers one diagnostic or the element collection. The counters therefore do not equal the number of
/// findings, and a step can finish without running a diagnostic when its filter or the ignore list skips it.
/// A long element diagnostic reports its element counters while it runs, so the run is not frozen between steps.
/// The check counters leave out the element collection step, so one enabled check reads as one check in the window.
/// </remarks>
public sealed record DiagnosticRunProgress(
    int CompletedSteps,
    int TotalSteps,
    string? NextDiagnosticCode,
    int CurrentStepCompleted = 0,
    int CurrentStepTotal = 0,
    int CompletedChecks = 0,
    int TotalChecks = 0)
{
    /// <summary>Gets how far the element diagnostic that runs now has come, as a value from 0 to 1.</summary>
    public double CurrentStepFraction =>
        CurrentStepTotal <= 0 ? 0d : (double)CurrentStepCompleted / CurrentStepTotal;

    /// <summary>Gets how much of the run has finished, as a value from 0 to 1.</summary>
    public double Fraction =>
        TotalSteps <= 0 ? 1d : Math.Min(1d, (CompletedSteps + CurrentStepFraction) / TotalSteps);

    /// <summary>Gets whether every planned step has finished.</summary>
    public bool IsComplete => CompletedSteps >= TotalSteps;
}
