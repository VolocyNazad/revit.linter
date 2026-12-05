#if AFTER2022
namespace Revit.Linter.ElementDiagnostics.Diagnostics.FloorWithTolerantSketchCoordinates;

internal sealed class FloorWithTolerantSketchCoordinatesDiagnostic : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.FloorWithTolerantSketchCoordinates;
    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        var floor = (Floor)targetElement;

        XYZ basePoint = BasePoint.GetProjectBasePoint(document).Position;

        Sketch floorSketch = (Sketch)document.GetElement(floor.SketchId);

        List<double> lengthCollection = [];
        foreach (CurveArray curveArray in floorSketch.Profile)
        {
            foreach (var curve in curveArray)
            {
                if (curve is not Line line) continue;
                XYZ firstEnd = line.GetEndPoint(1);
                XYZ secondEnd = line.GetEndPoint(0);

                lengthCollection.AddRange([
                    firstEnd.X  - basePoint.X, firstEnd.Y  - basePoint.Y, firstEnd.Z  - basePoint.Z,
                    secondEnd.X - basePoint.X, secondEnd.Y - basePoint.Y, secondEnd.Z - basePoint.Z,
                ]);
            }
        }

        return DiagnosticFeedbacks.Of(TolerantLengthCheck.Check(document, lengthCollection));
    }
}
#endif