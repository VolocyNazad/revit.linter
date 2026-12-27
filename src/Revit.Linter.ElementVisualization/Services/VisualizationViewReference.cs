using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementAccentor.Abstractions.Services;

namespace Revit.Linter.ElementVisualization.Services;

/// <summary>Applies the reference state of the shared visualization view.</summary>
/// <remarks>
/// Temporary View Properties mode discards detail level, display style, category visibility, the
/// section box and the view's filter associations when it is turned off. It does not discard the
/// separate temporary hide/isolate mode or per-element overrides, so the pipeline sessions still own
/// those. The reference reset also removes the app-created filters that a failed restore could leave.
/// </remarks>
internal sealed class VisualizationViewReference(ILogger<VisualizationViewReference> logger)
    : IVisualizationViewReference
{
    /// <inheritdoc />
    public bool Apply(Document document, View3D view)
    {
        if (!view.IsValidObject || !view.Document.Equals(document)) return false;

        VisualizationWorksets.EnsureEditable(document, view);

        if (view.IsTemporaryViewPropertiesModeEnabled())
            Release(document, view);

        LogViewFilters(view);
        LogInsulationCategories(document, view);
        ResetToReference(document, view);

        if (!view.CanEnableTemporaryViewPropertiesMode())
        {
            logger.LogWarning(
                "Revit cannot enable Temporary View Properties mode on view {ViewName}; " +
                "the visualization sessions restore the view instead",
                view.Name);
            return false;
        }

        using var transaction = new Transaction(
            document, ElementVisualizationLocalizations.GetString("visualizationReference_enable_transaction"));
        transaction.Start();
        bool enabled = view.EnableTemporaryViewPropertiesMode(view.Id);
        transaction.Commit();

        if (enabled)
            logger.LogInformation(
                "Visualization view {ViewName} starts from its reference state", view.Name);
        else
            logger.LogWarning(
                "Temporary View Properties mode was not enabled on view {ViewName}", view.Name);
        return enabled;
    }

    /// <inheritdoc />
    public void Reset(Document document, View3D view)
    {
        if (!view.IsValidObject || !view.Document.Equals(document)) return;

        VisualizationWorksets.EnsureEditable(document, view);

        if (view.IsTemporaryViewPropertiesModeEnabled())
            Release(document, view);

        LogViewFilters(view);
        LogInsulationCategories(document, view);
        ResetToReference(document, view);
    }

    private void LogInsulationCategories(Document document, View3D view)
    {
        foreach (Category category in CategoryTree.All(document))
        {
            if (!category.Name.Contains("изоляц", StringComparison.OrdinalIgnoreCase)
                && !category.Name.Contains("Insulation", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            logger.LogInformation(
                "Visualization reference category {CategoryName} (parent {ParentName}): " +
                "can hide {CanHide}, hidden {Hidden}",
                category.Name,
                category.Parent?.Name ?? "<top>",
                view.CanCategoryBeHidden(category.Id),
                view.GetCategoryHidden(category.Id));
        }
    }

    private void LogViewFilters(View3D view)
    {
        ICollection<ElementId> filters = view.GetFilters();
        if (filters.Count == 0) return;

        logger.LogInformation(
            "The visualization view {ViewName} had {FilterCount} filters before the reference reset",
            view.Name, filters.Count);
    }

    /// <inheritdoc />
    public void Release(Document document, View3D view)
    {
        if (!view.IsValidObject || !view.Document.Equals(document)) return;
        if (!view.IsTemporaryViewPropertiesModeEnabled()) return;

        if (document.IsModifiable)
        {
            DisableTemporaryViewProperties(view);
            return;
        }

        using var transaction = new Transaction(
            document, ElementVisualizationLocalizations.GetString("visualizationReference_release_transaction"));
        transaction.Start();
        DisableTemporaryViewProperties(view);
        transaction.Commit();
    }

    private void DisableTemporaryViewProperties(View3D view)
    {
        view.EnableTemporaryViewPropertiesMode(ElementId.InvalidElementId);
        logger.LogInformation(
            "Visualization view {ViewName} returned to its reference state", view.Name);
    }

    private static void ResetToReference(Document document, View3D view)
    {
        if (document.IsModifiable)
        {
            ResetToReferenceCore(document, view);
            return;
        }

        using var transaction = new Transaction(
            document, ElementVisualizationLocalizations.GetString("visualizationReference_apply_transaction"));
        transaction.Start();
        ResetToReferenceCore(document, view);
        transaction.Commit();
    }

    private static void ResetToReferenceCore(Document document, View3D view)
    {
        ResetViewProperties(view);
        RemoveViewFilters(view);
        ShowAllCategories(document, view);
        VisualizationFilters.DeleteStale(document);
    }

    // Filters beat category overrides in Revit. A filter left on the app-owned view by a template or a
    // user would keep elements in their system colours and defeat the visualization, so the reference
    // state has no view filters.
    private static void RemoveViewFilters(View3D view)
    {
        foreach (ElementId filterId in view.GetFilters().ToArray())
            view.RemoveFilter(filterId);
    }

    private static void ResetViewProperties(View3D view)
    {
        if (view.ViewTemplateId != ElementId.InvalidElementId)
            view.ViewTemplateId = ElementId.InvalidElementId;
        if (view.HasDetailLevel() && view.CanModifyDetailLevel())
            view.DetailLevel = ViewDetailLevel.Fine;
        if (view.HasDisplayStyle() && view.CanModifyDisplayStyle())
            view.DisplayStyle = DisplayStyle.Shading;
        if (view.IsSectionBoxActive)
            view.IsSectionBoxActive = false;
        if (view.IsTemporaryHideIsolateActive())
            view.DisableTemporaryViewMode(TemporaryViewMode.TemporaryHideIsolate);
    }

    // Every hideable category is shown, including subcategories such as duct and pipe insulation and
    // lining. The document's top-level category collection does not enumerate subcategories, so they
    // are reached through Category.SubCategories. Showing only top-level categories left those
    // subcategories in whatever state a template or an earlier show left them.
    private static void ShowAllCategories(Document document, View3D view)
    {
        foreach (ElementId categoryId in CategoryTree.All(document).Select(category => category.Id))
        {
            if (!view.CanCategoryBeHidden(categoryId)) continue;
            if (view.GetCategoryHidden(categoryId))
                view.SetCategoryHidden(categoryId, false);
        }
    }
}
