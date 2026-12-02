using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.PreviewFeaturesPresenter.Models;

/// <summary>Remembers whether the user opted into the features that are still in preview.</summary>
/// <remarks>
/// The setting is separate from the preview checks: a user who shows the checks in development does not
/// automatically receive whole new features, and the other way round.
/// </remarks>
[StoreFile("previewFeatures.yml")]
public sealed class PreviewFeaturesSettings
{
    /// <summary>Gets or sets whether the preview features are available.</summary>
    public bool IsEnabled { get; set; }
}
