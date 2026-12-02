namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

/// <summary>Asks the user for the family files the batch check runs on.</summary>
internal interface IFamilyFileDialogService
{
    /// <summary>Shows the open-file dialog and returns the selected files.</summary>
    /// <param name="title">The localized dialog title.</param>
    /// <param name="filter">The localized file-type filter.</param>
    /// <returns>The selected files, or an empty list when the user cancels.</returns>
    IReadOnlyList<string> ShowOpenDialog(string title, string filter);
}
