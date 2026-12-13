using Microsoft.Extensions.Logging;
using Revit.Linter.ElementAccentor.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Services;

namespace Revit.Linter.ElementAccentor.Services;

internal sealed class SelectElementsService(ILogger<SelectElementsService> logger) : IAccentElementsService
{
    public AccentElementsType Type => AccentElementsType.SelectElements;

    public bool RunOnce(Document document, params ElementId[] elementIds)
    {
        new UIDocument(document).Selection.SetElementIds(elementIds);

        logger.LogInformation("Elements selected.");

        return true;
    }

    public IRestoreSession Apply(
        Document document,
        View view,
        IReadOnlyCollection<ElementId> elementIds)
    {
        UIDocument uiDocument = new(document);
        ElementId[] previousSelection = uiDocument.Selection.GetElementIds().ToArray();
        if (!RunOnce(document, elementIds.ToArray()))
            return RestoreSession.Empty;

        return new RestoreSession(() =>
        {
            if (!document.IsValidObject) return;

            // A visualization in another document is restored when the user shows a finding in the
            // active one. Revit only changes the selection of the active document, so the selection
            // of the inactive document is left as it is.
            using UIDocument uiDocument = new(document);
            if (uiDocument.Application?.ActiveUIDocument?.Document is not { } activeDocument
                || !activeDocument.Equals(document))
                return;

            uiDocument.Selection.SetElementIds(previousSelection);
        });
    }
}
