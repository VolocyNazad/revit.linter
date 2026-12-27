using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.WallHeightIsTolerant;

internal sealed class WallHeightIsTolerantDiagnostic(
    IDocumentQueryService? documentQueries = null) : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.WallHeightIsTolerant;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        var wall = (Wall)targetElement;

        Parameter parameter = wall.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM);
        if (parameter is null) return DiagnosticFeedbacks.Valid;
        double parameterValue = parameter.AsDouble();
        ForgeTypeId unitTypeId = DocumentGeometryQueries.GetLengthUnitTypeId(document, documentQueries);

        return DiagnosticFeedbacks.Of(TolerantLengthCheck.IsTolerant(parameterValue, unitTypeId)
            ? DiagnosticVerdict.Valid
            : DiagnosticVerdict.NotValid);
    }
}
