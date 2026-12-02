namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;

/// <summary>Holds the outcome of checking one selected file.</summary>
/// <param name="FilePath">The selected file.</param>
/// <param name="Status">How far the file was processed.</param>
/// <param name="DocumentTitle">The title of the opened document, or an empty string when it never opened.</param>
/// <param name="Findings">The findings of the file; empty when it was skipped or failed.</param>
/// <param name="SkipReason">Why the file was left out, or <see cref="BatchCheckSkipReason.None"/>.</param>
/// <param name="ErrorDetail">The failure text of an unreadable file, or <see langword="null"/>.</param>
internal sealed record BatchCheckFileResult(
    string FilePath,
    BatchCheckFileStatus Status,
    string DocumentTitle,
    IReadOnlyList<BatchCheckFinding> Findings,
    BatchCheckSkipReason SkipReason,
    string? ErrorDetail);
