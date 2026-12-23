using System.Text;
using System.Text.Json;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

internal sealed class JsonDiagnosticReportExporter : IDiagnosticReportExporter, IDiagnosticReportContentExporter
{
    // JsonSerializerOptions is intended for reuse: it caches serialization metadata.
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public string Extension => ".json";
    public string Filter => "JSON (*.json)|*.json";
    public string Format => "json";
    public string ContentType => "application/json";

    public void Export(
        string fileName,
        DiagnosticReportExportLabels labels,
        DiagnosticReportExportDocument document) =>
        File.WriteAllBytes(fileName, Render(labels, document));

    public byte[] Render(DiagnosticReportExportLabels labels, DiagnosticReportExportDocument document) =>
        new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(document, Options));
}
