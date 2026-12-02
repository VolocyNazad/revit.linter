namespace Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

/// <summary>Opens the windows of the features that are still in preview.</summary>
/// <remarks>
/// The preview features act only while <c>IPreviewFeaturesMode</c> is on. The mode itself is switched in
/// the settings window this contract opens, so a caller never decides what a preview feature does.
/// </remarks>
public interface IPreviewFeatures
{
    /// <summary>Shows the preview-feature settings window, or brings the open one forward.</summary>
    void ShowSettings();

    /// <summary>Shows the batch-check window, or brings the open one forward.</summary>
    /// <remarks>
    /// The window asks the user for family files as soon as it opens. A call while the preview-feature mode
    /// is off changes nothing.
    /// </remarks>
    void ShowBatchCheck();
}
