using Revit.Sugar;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.DetailCurveExists;

internal sealed class DetailCurveExistsDiagnosticFilter : IElementDiagnosticFilter
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.DetailCurveExists;

    public bool IsRelevantFor(Document document, Element element)
        => element is DetailCurve && element.Category is not null
        && element.Category.IsBuiltInCategory(BuiltInCategory.OST_Lines);
}
