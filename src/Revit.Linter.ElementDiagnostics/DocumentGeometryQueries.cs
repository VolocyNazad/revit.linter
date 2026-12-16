using Revit.Linter.DocumentQueries.Abstractions.Models;
using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics;

// Document-wide geometry settings do not depend on the element being checked, so they are read once
// per transaction cache generation instead of once per element. Without a query service, such as in a
// direct unit test, the value is read directly.
internal static class DocumentGeometryQueries
{
    private const string LengthUnitQuery = "element-diagnostics:length-unit";
    private const string ProjectBasePointQuery = "element-diagnostics:project-base-point";

    public static ForgeTypeId GetLengthUnitTypeId(Document document, IDocumentQueryService? documentQueries) =>
        documentQueries is null
            ? ReadLengthUnitTypeId(document)
            : documentQueries.GetOrCreate<ForgeTypeId, Document>(
                DocumentQueryKey.Create(document, LengthUnitQuery),
                document,
                static currentDocument => ReadLengthUnitTypeId(currentDocument));

    public static XYZ GetProjectBasePoint(Document document, IDocumentQueryService? documentQueries) =>
        documentQueries is null
            ? ReadProjectBasePoint(document)
            : documentQueries.GetOrCreate<XYZ, Document>(
                DocumentQueryKey.Create(document, ProjectBasePointQuery),
                document,
                static currentDocument => ReadProjectBasePoint(currentDocument));

    private static ForgeTypeId ReadLengthUnitTypeId(Document document) =>
        document.GetUnits().GetFormatOptions(SpecTypeId.Length).GetUnitTypeId();

    private static XYZ ReadProjectBasePoint(Document document) =>
        BasePoint.GetProjectBasePoint(document).Position;
}
