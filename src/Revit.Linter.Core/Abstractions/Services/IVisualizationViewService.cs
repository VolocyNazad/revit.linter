namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>
/// Finds, creates and prepares the persistent three-dimensional view used by diagnostic
/// visualization.
/// </summary>
/// <remarks>
/// The service works on a document only, so a caller resolves the active document and owns the
/// Revit UI interaction. The call must run in a Revit API context.
/// </remarks>
public interface IVisualizationViewService
{
    /// <summary>
    /// Returns the three-dimensional view used by diagnostic visualization, creating and preparing it
    /// when the document does not contain one.
    /// </summary>
    /// <param name="document">The project document that receives the view.</param>
    /// <returns>The persistent visualization view of the document.</returns>
    /// <remarks>
    /// The returned view is not activated: the caller owns the active-view change, because Revit
    /// rejects it while the document is modifiable.
    /// </remarks>
    View3D GetOrCreateView(Document document);
}
