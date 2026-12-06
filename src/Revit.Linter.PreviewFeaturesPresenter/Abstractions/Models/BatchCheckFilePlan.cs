namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;

/// <summary>Names one selected file and what the batch check will do with it.</summary>
/// <param name="FilePath">The full path of the selected file.</param>
/// <param name="SkipReason">
/// Why the batch leaves the file out, or <see cref="BatchCheckSkipReason.None"/> when it checks the file.
/// </param>
internal sealed record BatchCheckFilePlan(string FilePath, BatchCheckSkipReason SkipReason);
