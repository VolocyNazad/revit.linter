using Revit.Linter.Diagnostic.Abstractions.Models;

namespace Revit.Linter.RunDiagnosticPresenter.Abstractions;

/// <summary>Shows the progress of a diagnostic run and lets the user stop it between checks.</summary>
public interface IRunProgressPresenter
{
    /// <summary>Starts the progress of one run.</summary>
    /// <param name="documentTitle">The title of the document being checked.</param>
    /// <returns>The progress of the run, which the caller updates between steps and disposes at the end.</returns>
    IRunProgress Begin(string documentTitle);
}

/// <summary>Reports the progress of one diagnostic run and carries the user's stop request.</summary>
/// <remarks>
/// The window appears only when <see cref="Show"/> is called, so a fast run shows no window. The caller updates
/// the progress on the user-interface thread. Disposing the progress closes the window and stops listening for
/// the stop request.
/// </remarks>
public interface IRunProgress : IDisposable
{
    /// <summary>Gets whether the progress window is visible.</summary>
    bool IsVisible { get; }

    /// <summary>Gets the token that is cancelled when the user stops the run.</summary>
    CancellationToken CancellationToken { get; }

    /// <summary>Shows the progress window and keeps it in front of the window the user works in.</summary>
    void Show();

    /// <summary>Updates the counters and the check that runs next.</summary>
    /// <param name="progress">The progress of the run.</param>
    void Update(DiagnosticRunProgress progress);
}
