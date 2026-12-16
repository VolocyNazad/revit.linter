using Revit.Sugar;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.ModelCurveExists;

internal sealed class ModelCurveExistsDiagnosticFilter : IElementDiagnosticFilter
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.ModelCurveExists;

    public bool IsRelevantFor(Document document, Element element)
        => element is ModelCurve modelCurve && !modelCurve.IsReferenceLine && element.Category is not null 
        && element.Category.IsBuiltInCategory(BuiltInCategory.OST_Lines);
}
