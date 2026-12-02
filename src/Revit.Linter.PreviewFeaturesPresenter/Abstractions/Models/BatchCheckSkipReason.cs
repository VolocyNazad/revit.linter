namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;

/// <summary>Names why the batch check left a selected file out.</summary>
internal enum BatchCheckSkipReason
{
    /// <summary>The file was not skipped.</summary>
    None,

    /// <summary>The file is already open in Revit, so the batch leaves it to the user.</summary>
    AlreadyOpen,

    /// <summary>The file is not a family document, although the selection accepts families only.</summary>
    NotFamilyDocument,
}
