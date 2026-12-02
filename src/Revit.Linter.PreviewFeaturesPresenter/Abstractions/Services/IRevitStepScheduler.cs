namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

/// <summary>Runs one batch-check step in a valid Revit API context.</summary>
/// <remarks>
/// The batch needs the Revit idle step only as a moment when the API may be called. Keeping the step as a
/// plain action lets the batch and its tests stay free of the Revit UI types, which are loaded only by the
/// host adapter.
/// </remarks>
internal interface IRevitStepScheduler
{
    /// <summary>Schedules the action for a subsequent Revit idle step.</summary>
    /// <param name="action">The action to run.</param>
    /// <param name="cancellationToken">Cancels a step that has not started.</param>
    /// <returns>A task that completes after the action finished.</returns>
    Task RunAsync(Action action, CancellationToken cancellationToken = default);
}
