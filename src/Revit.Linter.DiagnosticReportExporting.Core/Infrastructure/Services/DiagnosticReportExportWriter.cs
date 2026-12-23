using Revit.Linter.Core.Abstractions;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

internal sealed class DiagnosticReportExportWriter : IDiagnosticReportExportWriter
{
    private readonly IReadOnlyList<IDiagnosticReportExporter> _exporters;

    public DiagnosticReportExportWriter(IEnumerable<IDiagnosticReportExporter> exporters)
    {
        _exporters = exporters.ToArray();
    }

    public IReadOnlyList<IDiagnosticReportExporter> Exporters => _exporters;

    public string SuggestFileName(DiagnosticReportExportRequest request) =>
        CreateExportFileName(DiagnosticReportExportDocumentFactory.GetDocumentTitle(request), request.ExportedAt.LocalDateTime);

    public DiagnosticReportExportResult Write(
        DiagnosticReportExportRequest request,
        string fileName,
        IDiagnosticReportExporter? exporter = null)
    {
        if (_exporters.Count == 0)
            return new(false, null, null);

        exporter ??= FindExporter(fileName);
        if (exporter is null)
            return new(false, null, null);

        string filePath = Path.ChangeExtension(fileName, exporter.Extension);
        exporter.Export(filePath, request.Labels, DiagnosticReportExportDocumentFactory.Create(request));
        return new(true, filePath, exporter.Extension);
    }

    private IDiagnosticReportExporter? FindExporter(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        return _exporters.FirstOrDefault(exporter =>
            string.Equals(exporter.Extension, extension, StringComparison.OrdinalIgnoreCase));
    }

    private static string CreateExportFileName(string document, DateTime timestamp) =>
        $"{FileNameSanitizer.Sanitize(document)}_{timestamp:yyyy-MM-dd_HH-mm-ss}";
}
