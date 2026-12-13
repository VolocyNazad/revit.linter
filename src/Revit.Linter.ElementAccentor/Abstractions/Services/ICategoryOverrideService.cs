using Revit.Linter.ElementAccentor.Abstractions.Models;

namespace Revit.Linter.ElementAccentor.Abstractions.Services;

/// <summary>Applies and restores graphics overrides for whole categories in a view.</summary>
public interface ICategoryOverrideService
{
    /// <summary>Applies the style to every given category and captures the restore session.</summary>
    /// <param name="document">The Revit document that owns the view.</param>
    /// <param name="view">The view receiving the category overrides.</param>
    /// <param name="categoryIds">Categories to override; categories that refuse overrides are skipped.</param>
    /// <param name="style">Graphics properties assigned to each category.</param>
    /// <returns>A session that returns every changed category to its previous overrides.</returns>
    IRestoreSession Apply(
        Document document,
        View view,
        IReadOnlyCollection<ElementId> categoryIds,
        ViewGraphicsStyle style);
}
