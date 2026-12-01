using Autodesk.Revit.DB;

namespace Revit.Linter.Diagnostic.RevitTests;

internal static class ViewTestDocuments
{
    /// <summary>Creates a view template from a floor plan and returns its identifier.</summary>
    public static ElementId CreateViewTemplate(Document document)
    {
        using Transaction transaction = new(document, "Create test view template");
        transaction.Start();
        View plan = new FilteredElementCollector(document)
            .OfClass(typeof(View))
            .Cast<View>()
            .First(view => view.ViewType == ViewType.FloorPlan && !view.IsTemplate);
        ElementId templateId = plan.CreateViewTemplate().Id;
        transaction.Commit();
        return templateId;
    }
}
