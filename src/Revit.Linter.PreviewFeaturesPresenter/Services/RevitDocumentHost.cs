using Autodesk.Revit.ApplicationServices;
using Revit.Context.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Reads the Revit application of the running session from the host context.</summary>
internal sealed class RevitDocumentHost(IRevitContext revitContext) : IRevitDocumentHost
{
    public Application Application => revitContext.Application
        ?? throw new InvalidOperationException("The Revit application is not initialized yet.");
}
