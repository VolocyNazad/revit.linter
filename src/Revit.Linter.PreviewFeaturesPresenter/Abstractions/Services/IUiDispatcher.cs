namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

/// <summary>Moves the updates of a finished Revit step back to the user-interface thread.</summary>
/// <remarks>
/// A batch step completes on a thread that is not the user-interface thread, so observable properties and the
/// save-file dialog must be reached through this seam. Keeping it behind an interface lets the view-model tests
/// run the same progress code without a WPF message loop.
/// </remarks>
internal interface IUiDispatcher
{
    /// <summary>Runs the action on the user-interface thread.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>A task that completes after the action finished.</returns>
    Task InvokeAsync(Action action);
}
