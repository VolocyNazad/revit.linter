using Revit.Linter.Diagnostic.Abstractions.Models;

namespace Revit.Linter.Diagnostic.Abstractions.Services;

/// <summary>Runs the diagnostics of one document one step at a time.</summary>
/// <remarks>
/// A step executes one diagnostic or collects the elements the element diagnostics check. A caller that keeps
/// the user interface responsive calls <see cref="ExecuteNextStep"/> in a Revit API context, for example in one
/// idle event per step, and lets the user stop the run between steps. A diagnostic that is already running is
/// never interrupted, so a stopped run keeps every finding it published before the stop.
/// </remarks>
public interface IDiagnosticRun : IDisposable
{
    /// <summary>Gets how far the run has come.</summary>
    DiagnosticRunProgress Progress { get; }

    /// <summary>Gets whether every planned step has finished.</summary>
    bool IsCompleted { get; }

    /// <summary>Gets the outcome of the steps that ran.</summary>
    /// <remarks>
    /// The result becomes <see cref="DiagnosticServiceResult.Failed"/> when a diagnostic or the element
    /// collection fails. A run that the caller stops early keeps the result of the steps that ran.
    /// </remarks>
    DiagnosticServiceResult Result { get; }

    /// <summary>Executes the next planned step.</summary>
    /// <param name="cancellationToken">The token that asks the run to stop at the next safe point.</param>
    /// <param name="progress">
    /// Receives the run progress while a long element diagnostic visits its elements, or <see langword="null"/>
    /// when the caller only reads <see cref="Progress"/> after the step.
    /// </param>
    /// <returns>The outcome of the run after the step.</returns>
    /// <remarks>
    /// Call this method in a Revit API context and on the thread that created the run. Calling it after
    /// <see cref="IsCompleted"/> returns the current result without doing any work. The run checks the token
    /// before a step and between elements; a diagnostic that runs for seconds observes it between its own
    /// probes when it implements <c>ICancellableElementDiagnostic</c>. A diagnostic that does not implement the
    /// interface finishes before the run stops. Progress reports arrive on the calling thread; a caller that
    /// shows them in a window dispatches them to that window's thread.
    /// </remarks>
    DiagnosticServiceResult ExecuteNextStep(
        CancellationToken cancellationToken = default,
        IProgress<DiagnosticRunProgress>? progress = null);
}
