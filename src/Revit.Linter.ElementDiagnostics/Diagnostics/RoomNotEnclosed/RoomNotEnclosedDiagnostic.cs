using Autodesk.Revit.DB.Architecture;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.RoomNotEnclosed;

internal sealed class RoomNotEnclosedDiagnostic : IElementDiagnostic
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.RoomNotEnclosed;

    public IReadOnlyList<DiagnosticFeedback> Execute(Document document, View? view, Element targetElement)
    {
        var room = (Room)targetElement;
        SpatialElementBoundaryOptions options = new()
        {
            SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.Finish
        };
        var segments = room.GetBoundarySegments(options);
        return DiagnosticFeedbacks.Of(room.Area <= 0 && segments is not { Count: > 0 }
            ? DiagnosticVerdict.NotValid
            : DiagnosticVerdict.Valid);
    }
}
