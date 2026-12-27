namespace Revit.Linter.BatchCheckPresenter.Interactions.Abstractions;

/// <summary>Opens the batch-check window of the experimental features.</summary>
/// <remarks>
/// The batch check acts only while <c>IPreviewFeaturesMode</c> is on. The window asks the user for family
/// files as soon as it opens, so a call while the mode is off changes nothing.
/// </remarks>
public interface IBatchCheckPresenter
{
    /// <summary>Shows the batch-check window, or brings the open one forward.</summary>
    void Show();
}
