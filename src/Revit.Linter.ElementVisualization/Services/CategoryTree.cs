namespace Revit.Linter.ElementVisualization.Services;

/// <summary>Enumerates a document's categories together with every nested subcategory.</summary>
internal static class CategoryTree
{
    /// <summary>Returns every top-level category and all of its subcategories, recursively.</summary>
    /// <param name="document">The document whose categories are enumerated.</param>
    public static IEnumerable<Category> All(Document document)
    {
        foreach (Category category in document.Settings.Categories.Cast<Category>())
        {
            foreach (Category item in WithSubcategories(category))
                yield return item;
        }
    }

    private static IEnumerable<Category> WithSubcategories(Category category)
    {
        yield return category;

        foreach (Category subcategory in category.SubCategories.Cast<Category>())
        {
            foreach (Category item in WithSubcategories(subcategory))
                yield return item;
        }
    }
}
