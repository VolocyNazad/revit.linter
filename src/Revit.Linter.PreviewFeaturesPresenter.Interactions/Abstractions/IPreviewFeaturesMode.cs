namespace Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

/// <summary>Tells whether the user has opted into the preview features.</summary>
/// <remarks>
/// A preview feature is whole new functionality that is still in development, unlike a preview check,
/// which is a single diagnostic. The mode is the user's consent to use such features: while it is off,
/// their controls stay hidden; while it is on, they behave like the regular features. Changing the mode
/// raises <see cref="Changed"/> so the open views update their controls.
/// </remarks>
public interface IPreviewFeaturesMode
{
    /// <summary>Gets whether the user has enabled the preview features.</summary>
    bool IsEnabled { get; }

    /// <summary>Raised after the mode changes.</summary>
    event EventHandler? Changed;

    /// <summary>Changes the mode and remembers the choice.</summary>
    /// <param name="enabled">Whether the preview features are enabled.</param>
    void SetEnabled(bool enabled);
}
