using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.LocationLineElementWithTolerantLength;

internal sealed class LocationLineElementWithTolerantLengthDiagnostic(
    IDocumentQueryService? documentQueries = null) : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.LocationLineElementWithTolerantLength;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        Line line = (Line)((LocationCurve)targetElement.Location).Curve;

        XYZ firstEnd = line.GetEndPoint(1);
        XYZ secondEnd = line.GetEndPoint(0);

        return DiagnosticFeedbacks.Of(TolerantLengthCheck.Check(
            document,
            documentQueries,
            firstEnd.X - secondEnd.X,
            firstEnd.Y - secondEnd.Y,
            firstEnd.Z - secondEnd.Z)
            ? DiagnosticVerdict.Valid
            : DiagnosticVerdict.NotValid);
    }
}
