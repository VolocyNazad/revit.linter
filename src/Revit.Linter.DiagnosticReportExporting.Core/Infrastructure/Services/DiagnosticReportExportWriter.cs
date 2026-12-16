using System.IO;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

internal sealed class DiagnosticReportExportWriter : IDiagnosticReportExportWriter
{
    private const string SchemaVersion = "1.2";
    private const string AllDocumentsScope = "AllDocuments";
    private const string DocumentScope = "Document";

    private readonly IReadOnlyList<IDiagnosticReportExporter> _exporters;

    public DiagnosticReportExportWriter(IEnumerable<IDiagnosticReportExporter> exporters)
    {
        _exporters = exporters.ToArray();
    }

    public IReadOnlyList<IDiagnosticReportExporter> Exporters => _exporters;

    public string SuggestFileName(DiagnosticReportExportRequest request) =>
        CreateExportFileName(GetDocumentTitle(request), request.ExportedAt.LocalDateTime);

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
        exporter.Export(filePath, request.Labels, CreateDocument(request));
        return new(true, filePath, exporter.Extension);
    }

    private IDiagnosticReportExporter? FindExporter(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        return _exporters.FirstOrDefault(exporter =>
            string.Equals(exporter.Extension, extension, StringComparison.OrdinalIgnoreCase));
    }

    private static string GetDocumentTitle(DiagnosticReportExportRequest request) =>
        string.IsNullOrWhiteSpace(request.TargetDocumentTitle)
            ? request.Labels.AllDocumentsText
            : request.TargetDocumentTitle!;

    private static DiagnosticReportExportDocument CreateDocument(DiagnosticReportExportRequest request) =>
        new(
            SchemaVersion,
            new DiagnosticReportExportMetadata(
                request.ExportedAt,
                request.RevitVersion,
                request.RevitBuild,
                request.AddInVersion,
                GetDocumentTitle(request),
                string.IsNullOrWhiteSpace(request.TargetDocumentTitle) ? AllDocumentsScope : DocumentScope,
                new DiagnosticReportExportFilters(
                    string.IsNullOrWhiteSpace(request.SearchText) ? null : request.SearchText,
                    request.Severities,
                    request.States,
                    request.IncludeIgnored),
                request.TotalItemCount,
                request.Items.Count),
            request.Items);

    private static string CreateExportFileName(string document, DateTime timestamp)
    {
        char[] invalidCharacters = Path.GetInvalidFileNameChars();
        string safeDocument = string.Concat(document.Select(character =>
            invalidCharacters.Contains(character) ? '_' : character));
        return $"{safeDocument}_{timestamp:yyyy-MM-dd_HH-mm-ss}";
    }
}
