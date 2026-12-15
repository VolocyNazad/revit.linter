using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.FamilyInstanceElevationIsTolerant;

internal sealed class FamilyInstanceElevationIsTolerantDiagnostic(
    IDocumentQueryService? documentQueries = null) : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.FamilyInstanceElevationIsTolerant;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        var familyInstance = (FamilyInstance)targetElement;

        Parameter parameter = familyInstance.get_Parameter(BuiltInParameter.INSTANCE_ELEVATION_PARAM);
        if (parameter is null) return DiagnosticFeedbacks.Valid;
        double parameterValue = parameter.AsDouble();
        ForgeTypeId unitTypeId = DocumentGeometryQueries.GetLengthUnitTypeId(document, documentQueries);

        return DiagnosticFeedbacks.Of(TolerantLengthCheck.IsTolerant(parameterValue, unitTypeId)
            ? DiagnosticVerdict.Valid
            : DiagnosticVerdict.NotValid);
    }
}
