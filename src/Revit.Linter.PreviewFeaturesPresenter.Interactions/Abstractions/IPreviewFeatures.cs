namespace Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

/// <summary>Opens the settings window and the windows of the experimental features.</summary>
/// <remarks>
/// The experimental features act only while <c>IPreviewFeaturesMode</c> is on. The mode itself is switched
/// in the settings window this contract opens, so a caller never decides what an experimental feature does.
/// </remarks>
public interface IPreviewFeatures
{
    /// <summary>Shows the settings window, or brings the open one forward.</summary>
    void ShowSettings();

    /// <summary>Shows the batch-check window, or brings the open one forward.</summary>
    /// <remarks>
    /// The window asks the user for family files as soon as it opens. A call while the preview-feature mode
    /// is off changes nothing.
    /// </remarks>
    void ShowBatchCheck();
}
