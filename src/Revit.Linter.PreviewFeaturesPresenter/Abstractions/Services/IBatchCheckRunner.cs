using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;

namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

/// <summary>Checks the selected family files one by one.</summary>
internal interface IBatchCheckRunner
{
    /// <summary>Opens every selected file, checks it and closes it without saving.</summary>
    /// <param name="filePaths">The selected files, in the order they should be checked.</param>
    /// <param name="progress">Receives each file result as soon as the file is done.</param>
    /// <param name="cancellationToken">Stops the batch before the next file opens.</param>
    /// <returns>One result per processed file, in the selected order.</returns>
    /// <remarks>
    /// Each file is checked in its own Revit idle step, so Revit answers between files and the window can
    /// show progress. A file that cannot be opened or checked does not stop the batch. The documents are
    /// opened and closed without a save, so the files on disk stay untouched.
    /// </remarks>
    Task<IReadOnlyList<BatchCheckFileResult>> CheckAsync(
        IReadOnlyList<string> filePaths,
        IProgress<BatchCheckFileResult>? progress = null,
        CancellationToken cancellationToken = default);
}
