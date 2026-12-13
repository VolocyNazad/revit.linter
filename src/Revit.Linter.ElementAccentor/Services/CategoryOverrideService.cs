using Microsoft.Extensions.Logging;
using Revit.Linter.ElementAccentor.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Services;

namespace Revit.Linter.ElementAccentor.Services;

/// <summary>Applies graphics overrides for whole categories and restores the previous ones.</summary>
internal sealed class CategoryOverrideService(ILogger<CategoryOverrideService> logger)
    : ICategoryOverrideService
{
    private readonly ILogger<CategoryOverrideService> _logger = logger;

    public IRestoreSession Apply(
        Document document,
        View view,
        IReadOnlyCollection<ElementId> categoryIds,
        ViewGraphicsStyle style)
    {
        List<CategoryOverrides> applied = [];
        try
        {
            TransactionExecutor.Execute(document, ElementAccentorLocalizations.GetString("applyCategoryOverrides_transaction"), () =>
            {
                foreach (ElementId categoryId in categoryIds)
                {
                    CategoryOverrides? overrides = ApplyOne(document, view, categoryId, style);
                    if (overrides is not null) applied.Add(overrides);
                }
            });
        }
        catch
        {
            DisposeOverrides(applied);
            throw;
        }

        return new RestoreSession(() =>
        {
            if (applied.Count == 0) return;

            // The overrides are disposable and are released only when the restore is over: a retained
            // session must still be able to retry a failure that was not the loss of the view.
            if (!document.IsValidObject || !view.IsValidObject)
            {
                DisposeOverrides(applied);
                applied = [];
                return;
            }

            List<CategoryOverrides> pending = applied;
            TransactionExecutor.Execute(document, ElementAccentorLocalizations.GetString("restoreCategoryOverrides_transaction"), () =>
            {
                foreach (CategoryOverrides overrides in pending)
                    view.SetCategoryOverrides(overrides.CategoryId, overrides.Previous);
            });

            DisposeOverrides(pending);
            applied = [];
        });
    }

    // Not every model category accepts overrides; the map covers as many as Revit allows instead of
    // failing the whole visualization on one category.
    private CategoryOverrides? ApplyOne(
        Document document,
        View view,
        ElementId categoryId,
        ViewGraphicsStyle style)
    {
        OverrideGraphicSettings? previous = null;
        try
        {
            previous = view.GetCategoryOverrides(categoryId);

            using OverrideGraphicSettings graphics = new();
            ViewGraphicsStyleApplicator.Apply(document, graphics, style);
            view.SetCategoryOverrides(categoryId, graphics);
            return new CategoryOverrides(categoryId, previous);
        }
        catch (Autodesk.Revit.Exceptions.ArgumentException exception)
        {
            _logger.LogInformation(
                exception,
                "Category {CategoryId} does not accept graphic overrides in view {ViewName}; skipping it",
                categoryId, view.Name);
            previous?.Dispose();
            return null;
        }
        catch
        {
            previous?.Dispose();
            throw;
        }
    }

    private static void DisposeOverrides(IEnumerable<CategoryOverrides> overrides)
    {
        foreach (CategoryOverrides item in overrides) item.Previous.Dispose();
    }

    private sealed record CategoryOverrides(ElementId CategoryId, OverrideGraphicSettings Previous);
}
