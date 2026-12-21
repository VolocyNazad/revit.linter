using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;
namespace Revit.Linter.Diagnostic.Services;

/// <summary>The preview mode of a composition that has no user setting for it.</summary>
/// <remarks>
/// The add-in replaces this registration with the user's setting; a host that composes the catalog alone keeps
/// the preview checks hidden, which is the safe default.
/// </remarks>
internal sealed class DisabledPreviewMode : IPreviewMode
{
    /// <inheritdoc />
    public bool IsEnabled => false;

    /// <inheritdoc />
#pragma warning disable CS0067 // The mode cannot change in this composition; the interface still requires the event.
    public event EventHandler? Changed;
#pragma warning restore CS0067

    /// <inheritdoc />
    public void SetEnabled(bool enabled) => _ = enabled;
}
