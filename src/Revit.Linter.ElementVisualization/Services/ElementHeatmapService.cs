using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementAccentor.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using System.Diagnostics;

namespace Revit.Linter.ElementVisualization.Services;

/// <summary>
/// Colours diagnostic target elements by the severity and the number of their failed checks.
/// </summary>
/// <remarks>
/// The map uses the same fixed colour table as the report-pane legend: one hue per severity and a
/// brightness that grows with the number of distinct checks. Elements without model geometry or
/// elements that the view does not display are skipped instead of failing the whole map. Each finding
/// group is a reversible temporary selection filter, and the nearly transparent background is
/// reversible category overrides, so a large model needs one call per group and per category instead
/// of one per element. The filter overrides win over the category overrides, so findings stay opaque;
/// the finding style avoids a surface transparency of 0, which Revit treats as no override.
/// </remarks>
internal sealed class ElementHeatmapService(
    IOverrideFilterGraphicsService overrideFilterGraphicsService,
    ICategoryOverrideService categoryOverrideService,
    ISetCategoryVisibilityService setCategoryVisibilityService,
    IVisualizationViewReference visualizationViewReference,
    ILogger<ElementHeatmapService> logger) : IElementHeatmapService
{
    // The background keeps only a faint trace of the model: enough to keep the context readable.
    private const int UncoloredTransparency = 99;

    // Levels, scope boxes and grids only clutter the isometric view and are never diagnostic targets.
    // System elements (piping, duct and MEP zones) have no model geometry: they draw their system
    // lines in the system colour, which the graphic overrides do not cover, so they are hidden too.
    // Linked models are hidden as well: the map colours only model geometry of the host document.
    private static readonly BuiltInCategory[] AlwaysHiddenCategories =
    [
        BuiltInCategory.OST_Levels,
        BuiltInCategory.OST_VolumeOfInterest,
        BuiltInCategory.OST_Grids,
        BuiltInCategory.OST_PipingSystem,
        BuiltInCategory.OST_DuctSystem,
        BuiltInCategory.OST_MEPSystemZone,
        BuiltInCategory.OST_RvtLinks
    ];

    // The center lines, contours, rise and drop symbols of MEP elements are subcategories. The
    // category override of the element category does not cover them, and they keep their own line
    // style, so they are hidden with the other background decorations.
    private static readonly HashSet<BuiltInCategory> MepMainCategories =
    [
        BuiltInCategory.OST_DuctCurves,
        BuiltInCategory.OST_FlexDuctCurves,
        BuiltInCategory.OST_DuctFitting,
        BuiltInCategory.OST_DuctAccessory,
        BuiltInCategory.OST_DuctTerminal,
        BuiltInCategory.OST_PipeCurves,
        BuiltInCategory.OST_FlexPipeCurves,
        BuiltInCategory.OST_PipeFitting,
        BuiltInCategory.OST_PipeAccessory,
        BuiltInCategory.OST_CableTray,
        BuiltInCategory.OST_CableTrayFitting,
        BuiltInCategory.OST_Conduit,
        BuiltInCategory.OST_ConduitFitting,
        BuiltInCategory.OST_FabricationDuctwork,
        BuiltInCategory.OST_FabricationPipework
    ];

    /// <inheritdoc />
    public IElementHeatmapSession Apply(
        Document document,
        View view,
        IReadOnlyList<FindingHeatmapEntry> entries)
    {
        if (entries.Count == 0) return new ElementHeatmapSession(document, [], 0, 0, logger);

        VisualizationWorksets.EnsureEditable(document, view);

        // The map draws surfaces and needs the same view state as a finding show: no view template,
        // fine detail and shaded display. It runs without Temporary View Properties, so the view stays
        // at the reference state after the map is removed.
        if (view is View3D view3D)
            visualizationViewReference.Reset(document, view3D);

        if (view.HasDetailLevel() && view.HasDisplayStyle())
            logger.LogInformation(
                "The findings heat map starts in view {ViewName} with detail {DetailLevel}, display " +
                "{DisplayStyle}, template {ViewTemplateId}",
                view.Name, view.DetailLevel, view.DisplayStyle, view.ViewTemplateId);

        ICollection<ElementId> existingFilters = view.GetFilters();
        if (existingFilters.Count > 0)
            logger.LogInformation(
                "The findings heat map view still has {FilterCount} filters: {FilterNames}",
                existingFilters.Count,
                string.Join(", ", existingFilters.Select(
                    filterId => document.GetElement(filterId)?.Name ?? filterId.ToString())));

        if (!view.AreGraphicsOverridesAllowed())
            throw new InvalidOperationException(
                $"Graphics overrides are not allowed in view '{view.Name}'.");

        Stopwatch stopwatch = Stopwatch.StartNew();
        IList<Element> displayedElements = new FilteredElementCollector(document, view.Id)
            .WhereElementIsNotElementType()
            .ToElements();
        HashSet<ElementId> displayedElementIds = new(displayedElements.Count);
        for (int index = 0; index < displayedElements.Count; index++)
            displayedElementIds.Add(displayedElements[index].Id);
        logger.LogInformation(
            "The findings heat map collected {ElementCount} displayed elements at {ElapsedMilliseconds:F0} ms",
            displayedElements.Count, stopwatch.Elapsed.TotalMilliseconds);

        Dictionary<ElementId, FindingHeatmapEntry> values = Normalize(entries);
        int skippedCount = 0;
        Dictionary<(DiagnosticSeverity Severity, int Level), List<ElementId>> groups = [];
        foreach (FindingHeatmapEntry entry in values.Values)
        {
            if (!CanBeColored(document, view, entry.ElementId, displayedElementIds))
            {
                skippedCount++;
                continue;
            }

            (DiagnosticSeverity Severity, int Level) key =
                (entry.Severity, FindingHeatmapScale.GetLevel(entry.Count));
            if (!groups.TryGetValue(key, out List<ElementId>? elementIds))
            {
                elementIds = [];
                groups[key] = elementIds;
            }

            elementIds.Add(entry.ElementId);
        }

        int coloredCount = 0;
        foreach (List<ElementId> groupIds in groups.Values)
            coloredCount += groupIds.Count;
        if (groups.Count == 0)
        {
            logger.LogInformation(
                "The findings heat map has no elements to colour in document {DocumentTitle}: " +
                "{SkippedCount} elements were skipped",
                document.Title, skippedCount);
            return new ElementHeatmapSession(document, [], 0, skippedCount, logger);
        }

        logger.LogInformation(
            "The findings heat map classified {EntryCount} findings at {ElapsedMilliseconds:F0} ms: " +
            "{ColoredCount} coloured in {GroupCount} groups, {SkippedCount} skipped",
            values.Count, stopwatch.Elapsed.TotalMilliseconds, coloredCount, groups.Count, skippedCount);

        // Model categories become the transparent background. One override per category replaces the
        // thousands of per-element overrides a large model would need. Only categories with elements
        // outside the findings are changed, so a map over a few categories does not touch every
        // category Revit knows.
        //
        // The finding filters win over these category overrides only when they set a value that
        // differs from the Revit default. A surface transparency of 0 is such a default, so the
        // finding style uses 1 percent: otherwise the category's nearly transparent override leaves
        // the finding with a red line and no visible surface.
        HashSet<ElementId> coloredIds = [];
        foreach (List<ElementId> groupIds in groups.Values)
        {
            for (int index = 0; index < groupIds.Count; index++)
                coloredIds.Add(groupIds[index]);
        }

        HashSet<ElementId> backgroundCategoryIdSet = [];
        List<ElementId> backgroundCategoryIds = [];
        for (int index = 0; index < displayedElements.Count; index++)
        {
            Element element = displayedElements[index];
            if (coloredIds.Contains(element.Id)) continue;
            if (element is MEPSystem or SpatialElement or RevitLinkInstance) continue;
            if (element.Category is not { CategoryType: CategoryType.Model } category) continue;

            if (backgroundCategoryIdSet.Add(category.Id))
                backgroundCategoryIds.Add(category.Id);
        }

        // An MEP element takes its line colour from MEPSystemType.LineColor, which overrides the line
        // colour of a category override. A 3D view also refuses to hide the system categories, so the
        // MEP elements need one background filter: a filter override beats the system colour. Every
        // element that can belong to a system is collected, because a system's own element list does
        // not always contain flexible ducts and other connected parts.
        bool systemsEnabled = document.Application.IsSystemsEnabled;
        HashSet<ElementId> backgroundSystemIds = [];
        for (int index = 0; index < displayedElements.Count; index++)
        {
            Element element = displayedElements[index];
            if (!IsMepElement(element, systemsEnabled)) continue;
            if (coloredIds.Contains(element.Id)) continue;

            backgroundSystemIds.Add(element.Id);
        }

        for (int index = 0; index < displayedElements.Count; index++)
        {
            if (displayedElements[index] is not MEPSystem system) continue;

            foreach (Element element in system.Elements)
            {
                ElementId elementId = element.Id;
                if (!displayedElementIds.Contains(elementId) || coloredIds.Contains(elementId)) continue;

                backgroundSystemIds.Add(elementId);
            }
        }

        using TransactionGroup? transactionGroup = VisualizationTransactions.StartGroup(
            document, ElementVisualizationLocalizations.GetString("heatmapApply_transactionGroup"));
        List<IRestoreSession> sessions = [];
        try
        {
            // A failed restore can leave the filters of an earlier map in the document. They keep the
            // findings coloured even when no session owns them any more, so the app's filters are
            // removed before the new map creates its own.
            DeleteStaleFilters(document);

            // The map shows only model geometry: levels, grids, systems, links and every analytical and
            // annotation category are hidden for the duration of the map.
            List<BuiltInCategory> hiddenCategories = [.. AlwaysHiddenCategories];
            HashSet<BuiltInCategory> hiddenCategorySet = [.. AlwaysHiddenCategories];
            foreach (Category category in document.Settings.Categories)
            {
                if (category.Parent is not null) continue;
                if (category.CategoryType is not (CategoryType.AnalyticalModel or CategoryType.Annotation))
                    continue;

                BuiltInCategory categoryId = ToBuiltInCategory(category.Id);
                if (hiddenCategorySet.Add(categoryId))
                    hiddenCategories.Add(categoryId);
            }

            foreach (BuiltInCategory mainCategoryId in MepMainCategories)
            {
                Category? mainCategory = Category.GetCategory(document, mainCategoryId);
                if (mainCategory is null) continue;

                foreach (Category subcategory in mainCategory.SubCategories)
                {
                    BuiltInCategory categoryId = ToBuiltInCategory(subcategory.Id);
                    if (hiddenCategorySet.Add(categoryId))
                        hiddenCategories.Add(categoryId);
                }
            }

            sessions.Add(setCategoryVisibilityService.Apply(
                document, view, hiddenCategories, CategoryVisibilityMode.Hide));

            foreach (BuiltInCategory category in AlwaysHiddenCategories)
            {
                Category? categoryElement = Category.GetCategory(document, category);
                if (categoryElement is not { } element)
                {
                    logger.LogInformation(
                        "The findings heat map category {Category} is not present in the document",
                        category);
                    continue;
                }

                logger.LogInformation(
                    "The findings heat map category {Category}: can hide {CanHide}, hidden {Hidden}",
                    category,
                    view.CanCategoryBeHidden(element.Id),
                    view.GetCategoryHidden(element.Id));
            }

            ViewGraphicsStyle uncoloredStyle = CreateUncoloredStyle(view);
            sessions.Add(categoryOverrideService.Apply(
                document, view, backgroundCategoryIds, uncoloredStyle));
            logger.LogInformation(
                "The findings heat map applied the background to {CategoryCount} model categories at " +
                "{ElapsedMilliseconds:F0} ms",
                backgroundCategoryIds.Count, stopwatch.Elapsed.TotalMilliseconds);

            if (backgroundSystemIds.Count > 0)
            {
                sessions.Add(overrideFilterGraphicsService.Apply(
                    document, view, backgroundSystemIds, uncoloredStyle));
                logger.LogInformation(
                    "The findings heat map applied the background to {SystemCount} MEP elements " +
                    "at {ElapsedMilliseconds:F0} ms",
                    backgroundSystemIds.Count, stopwatch.Elapsed.TotalMilliseconds);
            }

            foreach (KeyValuePair<(DiagnosticSeverity Severity, int Level), List<ElementId>> group in groups)
            {
                FindingHeatmapColor color =
                    FindingHeatmapScale.GetColor(group.Key.Severity, CountOfLevel(group.Key.Level));
                sessions.Add(overrideFilterGraphicsService.Apply(
                    document, view, group.Value, CreateStyle(color)));
            }

            logger.LogInformation(
                "The findings heat map applied {GroupCount} colour filters at {ElapsedMilliseconds:F0} ms",
                groups.Count, stopwatch.Elapsed.TotalMilliseconds);

            VisualizationTransactions.Assimilate(transactionGroup);

            logger.LogInformation(
                "Applied the findings heat map in view {ViewName} of document {DocumentTitle}: " +
                "{ColoredCount} elements in {GroupCount} colour groups, {CategoryCount} categories in " +
                "the background, {SkippedCount} elements skipped, {ElapsedMilliseconds:F0} ms",
                view.Name, document.Title, coloredCount, groups.Count, backgroundCategoryIds.Count,
                skippedCount, stopwatch.Elapsed.TotalMilliseconds);
            return new ElementHeatmapSession(document, sessions, coloredCount, skippedCount, logger);
        }
        catch (Exception exception)
        {
            VisualizationTransactions.RollBack(transactionGroup);
            DisposeSessions(sessions);
            logger.LogError(
                exception,
                "Failed to apply the findings heat map in view {ViewName} of document {DocumentTitle}",
                view.Name, document.Title);
            throw new InvalidOperationException(
                $"The findings heat map could not be applied in view '{view.Name}'.", exception);
        }
    }

    // The colour of a group is decided by the count band, so every level of a severity gets its own
    // style. A count inside a band maps to the same style as the band's first count.
    private static int CountOfLevel(int level) => FindingHeatmapScale.CountBands[level].MinimumCount;

    private static ViewGraphicsStyle CreateStyle(FindingHeatmapColor color)
    {
        Color revitColor = new(color.Red, color.Green, color.Blue);
        return new ViewGraphicsStyle
        {
            Halftone = false,
            // Revit treats a surface transparency of 0 as "no override", so a category override
            // would still make the finding nearly transparent. One percent is invisible and does
            // override the category.
            Transparency = 1,
            ProjectionLines = new LineGraphicsStyle { Color = revitColor },
            CutLines = new LineGraphicsStyle { Color = revitColor },
            SurfaceForeground = new PatternGraphicsStyle
            {
                Color = revitColor,
                PatternName = "SolidFill",
                IsVisible = true,
            },
            SurfaceBackground = new PatternGraphicsStyle
            {
                Color = revitColor,
                PatternName = "SolidFill",
                IsVisible = true,
            },
        };
    }

    // The map can run inside an outer transaction, so the cleanup opens its own only when the
    // document is still editable.
    private static void DeleteStaleFilters(Document document)
    {
        if (document.IsModifiable)
        {
            VisualizationFilters.DeleteStale(document);
            return;
        }

        using Transaction cleanup = new(
            document, ElementVisualizationLocalizations.GetString("heatmapCleanup_transaction"));
        cleanup.Start();
        VisualizationFilters.DeleteStale(document);
        cleanup.Commit();
    }

    // The background surfaces become almost invisible through transparency, but line graphics have no
    // transparency. Their colour is set to the view background instead, so pipe, duct and other
    // centre lines fade into the background with the surfaces.
    private static ViewGraphicsStyle CreateUncoloredStyle(View view)
    {
        Color lineColor = GetBackgroundLineColor(view);
        return new ViewGraphicsStyle
        {
            Halftone = true,
            Transparency = UncoloredTransparency,
            ProjectionLines = new LineGraphicsStyle { Color = lineColor, Weight = 1 },
            CutLines = new LineGraphicsStyle { Color = lineColor },
        };
    }

    private static Color GetBackgroundLineColor(View view)
    {
        try
        {
            using ViewDisplayBackground background = view.GetBackground();
            if (background.BackgroundColor is { IsValid: true } color)
                return new Color(color.Red, color.Green, color.Blue);
        }
        catch (Exception)
        {
            // Some views do not expose a background; the light fallback still keeps the lines faint.
        }

        return new Color(235, 235, 235);
    }

    // The aggregation already returns one value per element; this normalization only guards the public
    // service boundary against callers that repeat an element and keeps the worst value.
    private static Dictionary<ElementId, FindingHeatmapEntry> Normalize(
        IReadOnlyList<FindingHeatmapEntry> entries)
    {
        Dictionary<ElementId, FindingHeatmapEntry> values = [];
        foreach (FindingHeatmapEntry entry in entries)
        {
            if (!values.TryGetValue(entry.ElementId, out FindingHeatmapEntry? current)
                || entry.Severity > current.Severity
                || (entry.Severity == current.Severity && entry.Count > current.Count))
            {
                values[entry.ElementId] = entry;
            }
        }

        return values;
    }

    // MEP curves (insulation and lining included), systems and MEP family instances take the line
    // colour from the system type instead of from the category override. MEPModel is available only
    // when a systems discipline is enabled, so a Revit without MEP skips that check.
    private static bool IsMepElement(Element element, bool systemsEnabled) =>
        element is MEPSystem or MEPCurve
        || (element.Category is { } category
            && MepMainCategories.Contains(ToBuiltInCategory(category.Id)))
        || (systemsEnabled
            && element is FamilyInstance familyInstance
            && familyInstance.MEPModel is not null);

    // The service addresses categories by BuiltInCategory; document categories carry the same value
    // in their element id.
    private static BuiltInCategory ToBuiltInCategory(ElementId categoryId) =>
#if AFTER2024
        (BuiltInCategory)categoryId.Value;
#else
        (BuiltInCategory)categoryId.IntegerValue;
#endif

    private static void DisposeSessions(IReadOnlyList<IRestoreSession> sessions)
    {
        for (int index = sessions.Count - 1; index >= 0; index--)
        {
            try
            {
                sessions[index].Dispose();
            }
            catch (Exception)
            {
                // The session has already logged the failure; disposal is best-effort.
            }
        }
    }

    private static bool CanBeColored(
        Document document,
        View view,
        ElementId elementId,
        HashSet<ElementId> displayedElements)
    {
        Element? element = document.GetElement(elementId);
        if (element is null or ElementType) return false;
        // Systems, spatial elements and links have no model geometry of their own: they draw system
        // lines or fills, which the graphic overrides do not colour the same way as geometry.
        if (element is MEPSystem or SpatialElement or RevitLinkInstance) return false;
        if (element.Category is not { CategoryType: CategoryType.Model }) return false;
        if (!displayedElements.Contains(elementId)) return false;

        // The bounding box is enough to skip elements without geometry; extracting the full geometry
        // of every finding made a large collision report take minutes.
        return element.get_BoundingBox(view) is not null;
    }
}
