using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Schedules a trigger continuation on the thread that owns the Revit API context.</summary>
internal interface ITriggerContinuationScheduler
{
    /// <summary>Runs an action on the Revit thread.</summary>
    /// <param name="action">The action to run.</param>
    /// <param name="cancellationToken">Cancels work that has not completed.</param>
    /// <returns>A task that completes after the action finishes.</returns>
    Task RunAsync(Action action, CancellationToken cancellationToken = default);
}

/// <summary>Adapts the Revit idling scheduler for trigger continuations.</summary>
internal sealed class RevitIdlingTriggerContinuationScheduler(IRevitIdlingScheduler idlingScheduler)
    : ITriggerContinuationScheduler
{
    /// <inheritdoc />
    public Task RunAsync(Action action, CancellationToken cancellationToken = default) =>
        idlingScheduler.RunAsync(_ => action(), cancellationToken);
}
