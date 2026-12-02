namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;

/// <summary>Describes how far the batch check has processed one selected file.</summary>
internal enum BatchCheckFileStatus
{
    /// <summary>The file is selected and waits for its turn.</summary>
    Pending,

    /// <summary>The file was checked; its findings are kept for the report.</summary>
    Completed,

    /// <summary>The file was left out on purpose, for example because it is already open.</summary>
    Skipped,

    /// <summary>The file could not be checked; the reason is reported.</summary>
    Failed,
}
