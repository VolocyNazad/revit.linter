namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>Keeps the visualization view at its reference state and uses Revit's temporary view mode.</summary>
/// <remarks>
/// The visualization view belongs to the app. Every show starts from a view without a template, with
/// fine detail and shaded display, without a section box or temporary isolation, and with all categories
/// visible. Revit's Temporary View Properties mode discards the view changes made during the show; the
/// temporary isolation and element overrides are restored by the pipeline sessions.
/// </remarks>
public interface IVisualizationViewReference
{
    /// <summary>Resets the view to the reference state and turns Temporary View Properties mode on.</summary>
    /// <param name="document">The document that owns the view.</param>
    /// <param name="view">The visualization view.</param>
    /// <returns>
    /// <see langword="true"/> when the temporary mode is on; <see langword="false"/> when Revit cannot
    /// enable it, in which case the pipeline sessions still restore the view.
    /// </returns>
    bool Apply(Document document, View3D view);

    /// <summary>Resets the view to the reference state without turning Temporary View Properties mode on.</summary>
    /// <param name="document">The document that owns the view.</param>
    /// <param name="view">The visualization view.</param>
    void Reset(Document document, View3D view);

    /// <summary>Turns Temporary View Properties mode off, returning the view to the reference state.</summary>
    /// <param name="document">The document that owns the view.</param>
    /// <param name="view">The visualization view.</param>
    void Release(Document document, View3D view);
}
