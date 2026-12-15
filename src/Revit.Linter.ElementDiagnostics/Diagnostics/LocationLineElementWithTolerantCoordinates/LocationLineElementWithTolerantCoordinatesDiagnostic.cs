using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.LocationLineElementWithTolerantCoordinates;

internal sealed class LocationLineElementWithTolerantCoordinatesDiagnostic(
    IDocumentQueryService? documentQueries = null) : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.LocationLineElementWithTolerantCoordinates;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        XYZ basePoint = DocumentGeometryQueries.GetProjectBasePoint(document, documentQueries);

        Line line = (Line)((LocationCurve)targetElement.Location).Curve;

        XYZ firstEnd = line.GetEndPoint(1);
        XYZ secondEnd = line.GetEndPoint(0);

        return DiagnosticFeedbacks.Of(TolerantLengthCheck.Check(
            document,
            documentQueries,
            firstEnd.X - basePoint.X,
            firstEnd.Y - basePoint.Y,
            firstEnd.Z - basePoint.Z,
            secondEnd.X - basePoint.X,
            secondEnd.Y - basePoint.Y,
            secondEnd.Z - basePoint.Z)
            ? DiagnosticVerdict.Valid
            : DiagnosticVerdict.NotValid);
    }
}
