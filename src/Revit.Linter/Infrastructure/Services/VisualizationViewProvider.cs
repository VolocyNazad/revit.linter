using Microsoft.Extensions.Logging;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.Infrastructure.Services;

/// <summary>
/// Resolves the active project document and activates the view a visualization runs in. The
/// document-bound creation and preparation of the view live in the element visualization module.
/// </summary>
internal sealed class VisualizationViewProvider(
    IRevitUiContext revitContext,
    IVisualizationViewService visualizationViewService,
    ILogger<VisualizationViewProvider> logger) : IVisualizationViewProvider
{
    public View3D GetOrCreateView()
    {
        UIDocument? uiDocument = revitContext.UIApplication?.ActiveUIDocument;
        if (uiDocument is null)
            throw new InvalidOperationException("No project document is active.");

        Document document = uiDocument.Document;
        if (document.IsFamilyDocument)
            throw new InvalidOperationException("Diagnostic visualization requires a project document.");

        return visualizationViewService.GetOrCreateView(document);
    }

    public void Activate(View view)
    {
        UIDocument? uiDocument = revitContext.UIApplication?.ActiveUIDocument;
        if (uiDocument is null || !uiDocument.Document.Equals(view.Document))
        {
            logger.LogWarning(
                "The view {ViewName} was not activated because it does not belong to the active document",
                view.Name);
            return;
        }

        if (uiDocument.ActiveView is { } activeView && activeView.Id.Equals(view.Id)) return;
        uiDocument.ActiveView = view;
        logger.LogDebug(
            "Activated view {ViewName} in document {DocumentTitle}",
            view.Name, uiDocument.Document.Title);
    }
}
