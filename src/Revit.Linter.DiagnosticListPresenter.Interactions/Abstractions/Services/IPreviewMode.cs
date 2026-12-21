namespace Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

/// <summary>Tells whether the user has opted into the preview checks.</summary>
/// <remarks>
/// The mode is the user's consent to the checks that are still in preview. When the mode is off, the preview
/// checks are hidden and do not run; when it is on, they behave like the other checks. Changing the mode
/// refreshes the published catalog.
/// </remarks>
public interface IPreviewMode
{
    /// <summary>Gets whether the user has enabled the preview checks.</summary>
    bool IsEnabled { get; }

    /// <summary>Raised after the mode changes.</summary>
    event EventHandler? Changed;

    /// <summary>Changes the mode and remembers the choice.</summary>
    /// <param name="enabled">Whether the preview checks are enabled.</param>
    void SetEnabled(bool enabled);
}
