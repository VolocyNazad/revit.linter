using Autodesk.Revit.ApplicationServices;

namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

/// <summary>Supplies the Revit application the batch check opens documents with.</summary>
/// <remarks>
/// Opening and closing documents needs only the Revit API application, not the user-interface application.
/// The narrow seam keeps the batch and its tests away from the Revit UI assemblies, which the host adapter
/// reads from the live context.
/// </remarks>
internal interface IRevitDocumentHost
{
    /// <summary>Gets the Revit application of the running session.</summary>
    Application Application { get; }
}
