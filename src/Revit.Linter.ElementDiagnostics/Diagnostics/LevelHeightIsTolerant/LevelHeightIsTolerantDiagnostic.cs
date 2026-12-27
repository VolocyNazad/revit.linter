using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.LevelHeightIsTolerant;

internal sealed class LevelHeightIsTolerantDiagnostic(
    IDocumentQueryService? documentQueries = null) : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.LevelHeightIsTolerant;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        var level = (Level)targetElement;

        Parameter parameter = level.get_Parameter(BuiltInParameter.LEVEL_ELEV);
        if (parameter is null) return DiagnosticFeedbacks.Valid;
        double parameterValue = parameter.AsDouble();
        ForgeTypeId unitTypeId = DocumentGeometryQueries.GetLengthUnitTypeId(document, documentQueries);

        return DiagnosticFeedbacks.Of(TolerantLengthCheck.IsTolerant(parameterValue, unitTypeId)
            ? DiagnosticVerdict.Valid
            : DiagnosticVerdict.NotValid);
    }
}
