#if AFTER2022
using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.FloorWithTolerantSketchCoordinates;

internal sealed class FloorWithTolerantSketchCoordinatesDiagnostic(
    IDocumentQueryService? documentQueries = null) : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.FloorWithTolerantSketchCoordinates;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        var floor = (Floor)targetElement;

        XYZ basePoint = DocumentGeometryQueries.GetProjectBasePoint(document, documentQueries);
        ForgeTypeId unitTypeId = DocumentGeometryQueries.GetLengthUnitTypeId(document, documentQueries);

        Sketch floorSketch = (Sketch)document.GetElement(floor.SketchId);

        var tolerant = true;
        foreach (CurveArray curveArray in floorSketch.Profile)
        {
            foreach (var curve in curveArray)
            {
                if (curve is not Line line) continue;
                XYZ firstEnd = line.GetEndPoint(1);
                XYZ secondEnd = line.GetEndPoint(0);

                if (TolerantLengthCheck.IsTolerant(firstEnd.X - basePoint.X, unitTypeId) &&
                    TolerantLengthCheck.IsTolerant(firstEnd.Y - basePoint.Y, unitTypeId) &&
                    TolerantLengthCheck.IsTolerant(firstEnd.Z - basePoint.Z, unitTypeId) &&
                    TolerantLengthCheck.IsTolerant(secondEnd.X - basePoint.X, unitTypeId) &&
                    TolerantLengthCheck.IsTolerant(secondEnd.Y - basePoint.Y, unitTypeId) &&
                    TolerantLengthCheck.IsTolerant(secondEnd.Z - basePoint.Z, unitTypeId))
                {
                    continue;
                }

                tolerant = false;
                break;
            }

            if (!tolerant) break;
        }

        return DiagnosticFeedbacks.Of(tolerant ? DiagnosticVerdict.Valid : DiagnosticVerdict.NotValid);
    }
}
#endif
