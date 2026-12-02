namespace Revit.Linter.PreviewFeaturesPresenter.ViewModels;

/// <summary>Names one feature the preview mode adds, with the one line that tells what it does.</summary>
/// <param name="Title">The name of the feature.</param>
/// <param name="Description">The one-line description of the feature.</param>
internal sealed record PreviewFeatureItem(string Title, string Description);
