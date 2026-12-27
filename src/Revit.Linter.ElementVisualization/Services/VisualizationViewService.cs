using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementAccentor.Abstractions.Services;

namespace Revit.Linter.ElementVisualization.Services;

/// <summary>
/// Finds, creates and prepares the persistent three-dimensional view used by diagnostic
/// visualization.
/// </summary>
internal sealed class VisualizationViewService(ILogger<VisualizationViewService> logger)
    : IVisualizationViewService
{
    private const string VisualizationViewName = "Revit Linter — Visualization";

    // The visualization needs the fine geometry of the findings and shaded surfaces so the heat map
    // colours read correctly. A large model regenerates this view slower, so a pipeline can still change
    // the detail level or the display style with its own steps.
    private const ViewDetailLevel VisualizationDetailLevel = ViewDetailLevel.Fine;
    private const DisplayStyle VisualizationDisplayStyle = DisplayStyle.Shading;

    public View3D GetOrCreateView(Document document)
    {
        View3D? existingView = FindVisualizationView(document);
        if (existingView is not null)
        {
            VisualizationWorksets.EnsureEditable(document, existingView);
            PrepareVisualizationView(document, existingView);
            return existingView;
        }

        View3D view = CreateVisualizationView(document);
        logger.LogInformation(
            "Created diagnostic visualization view {ViewName} in document {DocumentTitle}",
            view.Name, document.Title);
        return view;
    }

    private static View3D? FindVisualizationView(Document document) =>
        new FilteredElementCollector(document)
            .OfClass(typeof(View3D))
            .Cast<View3D>()
            .FirstOrDefault(view =>
                !view.IsTemplate &&
                view.Name.StartsWith(VisualizationViewName, StringComparison.Ordinal));

    private static View3D CreateVisualizationView(Document document)
    {
        ViewFamilyType? viewFamilyType = new FilteredElementCollector(document)
            .OfClass(typeof(ViewFamilyType))
            .Cast<ViewFamilyType>()
            .FirstOrDefault(type => type.ViewFamily == ViewFamily.ThreeDimensional);
        if (viewFamilyType is null)
            throw new InvalidOperationException("The document does not contain a three-dimensional view type.");

        using var transaction = new Transaction(
            document, ElementVisualizationLocalizations.GetString("visualizationView_create_transaction"));
        transaction.Start();
        View3D view = View3D.CreateIsometric(document, viewFamilyType.Id);
        view.Name = FindAvailableName(document);

        // A new view inherits the default template of its view type. That template may lock the detail
        // level and the display style the visualization needs, so the visualization view starts without
        // it. An existing visualization view keeps the template a user assigned to it.
        if (view.ViewTemplateId != ElementId.InvalidElementId)
            view.ViewTemplateId = ElementId.InvalidElementId;

        ApplyVisualizationViewSettings(view);
        transaction.Commit();
        return view;
    }

    // A view created by an earlier version keeps its original settings. They are rewritten once, so
    // an already open visualization view becomes as cheap to regenerate as a newly created one.
    private void PrepareVisualizationView(Document document, View3D view)
    {
        bool canSetDetailLevel = CanModifyDetailLevel(view);
        bool canSetDisplayStyle = CanModifyDisplayStyle(view);
        bool detailLevelDiffers = view.HasDetailLevel() && view.DetailLevel != VisualizationDetailLevel;
        bool displayStyleDiffers = view.HasDisplayStyle() && view.DisplayStyle != VisualizationDisplayStyle;

        if (detailLevelDiffers && !canSetDetailLevel)
        {
            logger.LogWarning(
                "The visualization view {ViewName} keeps its detail level {DetailLevel} because Revit does not allow changing it",
                view.Name, view.DetailLevel);
        }

        if (displayStyleDiffers && !canSetDisplayStyle)
        {
            logger.LogWarning(
                "The visualization view {ViewName} keeps its display style {DisplayStyle} because Revit does not allow changing it",
                view.Name, view.DisplayStyle);
        }

        bool needsDetailLevel = detailLevelDiffers && canSetDetailLevel;
        bool needsDisplayStyle = displayStyleDiffers && canSetDisplayStyle;
        if (!needsDetailLevel && !needsDisplayStyle) return;

        using var transaction = new Transaction(
            document, ElementVisualizationLocalizations.GetString("visualizationView_prepare_transaction"));
        transaction.Start();
        ApplyVisualizationViewSettings(view);
        transaction.Commit();
        logger.LogInformation(
            "Prepared diagnostic visualization view {ViewName} in document {DocumentTitle} for " +
            "{DetailLevel} detail and {DisplayStyle} display style",
            view.Name, document.Title, view.DetailLevel, view.DisplayStyle);
    }

    private static bool CanModifyDetailLevel(View3D view) =>
        view.HasDetailLevel() && view.CanModifyDetailLevel();

    private static bool CanModifyDisplayStyle(View3D view) =>
        view.HasDisplayStyle() && view.CanModifyDisplayStyle();

    private static void ApplyVisualizationViewSettings(View3D view)
    {
        if (CanModifyDetailLevel(view))
            view.DetailLevel = VisualizationDetailLevel;

        if (CanModifyDisplayStyle(view))
            view.DisplayStyle = VisualizationDisplayStyle;
    }

    private static string FindAvailableName(Document document)
    {
        HashSet<string> names = new FilteredElementCollector(document)
            .OfClass(typeof(View))
            .Cast<View>()
            .Select(view => view.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!names.Contains(VisualizationViewName)) return VisualizationViewName;

        int suffix = 2;
        while (names.Contains($"{VisualizationViewName} ({suffix})")) suffix++;
        return $"{VisualizationViewName} ({suffix})";
    }
}
