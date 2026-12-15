using Microsoft.Extensions.Logging;
using Revit.Linter.ElementAccentor.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using Revit.Linter.ElementAccentor.Infrastructure.Extensions;

namespace Revit.Linter.ElementAccentor.Services;

internal sealed class CutViewByElementsService(ILogger<CutViewByElementsService> logger) : IAccentElementsService
{
    private readonly ILogger<CutViewByElementsService> _logger = logger;

    public double Offset { get; set; } = 500;
    public AccentElementsType Type { get; } = AccentElementsType.CutViewByElements;

    public bool RunOnce(Document document, params ElementId[] elementIds)
        => Execute(document, document.ActiveView, elementIds);

    public IRestoreSession Apply(
        Document document,
        View view,
        IReadOnlyCollection<ElementId> elementIds)
    {
        if (view is not View3D view3D)
            return RestoreSession.Empty;

        bool wasActive = view3D.IsSectionBoxActive;
        BoundingBoxXYZ? previousSectionBox = view3D.GetSectionBox();
        if (!Execute(document, view, elementIds.ToArray()))
        {
            previousSectionBox?.Dispose();
            return RestoreSession.Empty;
        }

        return new RestoreSession(() =>
        {
            // A view without an active section box has nothing to put back: GetSectionBox
            // returns null and SetSectionBox would reject it.
            if (!document.IsValidObject || !view3D.IsValidObject)
            {
                previousSectionBox?.Dispose();
                previousSectionBox = null;
                return;
            }
            TransactionExecutor.Execute(document, ElementAccentorLocalizations.GetString("restoreSectionBox_transaction"), () =>
            {
                if (previousSectionBox is not null)
                    view3D.SetSectionBox(previousSectionBox);
                view3D.IsSectionBoxActive = wasActive;
            });
            // Disposed only after a successful restore so a retained session can still retry.
            previousSectionBox?.Dispose();
            previousSectionBox = null;
        });
    }

    private bool Execute(Document document, View? activeView, IReadOnlyCollection<ElementId> elementIds)
    {
        if (!elementIds.Any())
        {
            _logger.LogInformation("Failed get elements. The list of elements is empty.");
            return false;
        }
        if (activeView is null)
        {
            _logger.LogInformation("Active view not found.");
            return false;
        }
        if (activeView is not View3D view3D)
        {
            _logger.LogInformation("It's impossible to crop the view. You need a 3D view.");
            return false;
        }

        ICollection<Element> elements = [.. elementIds
            .Select(document.GetElement).Where(i => i is not null)];

        if (elements.Count < elementIds.Count)
        {
            _logger.LogInformation("Cut view failed. Not all elements exist in the model.");
            return false;
        }

        bool sectionBoxApplied = false;
        TransactionExecutor.Execute(document, ElementAccentorLocalizations.GetString("applySectionBox_transaction"), () =>
        {
            sectionBoxApplied = view3D.SetSectionBoxBy(elements, Offset, Offset, Offset);
            if (sectionBoxApplied)
                view3D.IsSectionBoxActive = true;
        });

        if (!sectionBoxApplied)
        {
            IReadOnlyList<ElementId> withoutBoundingBox = [.. elements
                .Where(element => element.get_BoundingBox(null) is null
                    && element.get_BoundingBox(view3D) is null)
                .Select(element => element.Id)];
            _logger.LogWarning(
                "Cut view failed. Elements do not have bounding boxes on the view. " +
                "View {ViewId} '{ViewName}', section box active: {IsSectionBoxActive}, " +
                "elements without a bounding box ({ElementCount}): {ElementIds}",
                view3D.Id,
                view3D.Name,
                view3D.IsSectionBoxActive,
                withoutBoundingBox.Count,
                withoutBoundingBox.Select(elementId => elementId.ToString()).ToArray());
            return false;
        }

        _logger.LogInformation(
            "View {ViewName} cut around {ElementCount} elements with {OffsetMillimeters} mm offset.",
            view3D.Name, elements.Count, Offset);

        return true;
    }

}
