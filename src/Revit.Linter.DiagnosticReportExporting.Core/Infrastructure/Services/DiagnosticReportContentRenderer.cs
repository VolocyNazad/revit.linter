using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

/// <summary>Renders the report format matched by its canonical name.</summary>
internal sealed class DiagnosticReportContentRenderer(
    IEnumerable<IDiagnosticReportExporter> exporters) : IDiagnosticReportContentRenderer
{
    private readonly IReadOnlyList<IDiagnosticReportContentExporter> _exporters =
        [.. exporters.OfType<IDiagnosticReportContentExporter>()];

    /// <inheritdoc />
    public DiagnosticReportRenderedContent? Render(DiagnosticReportExportRequest request, string format)
    {
        string normalized = DiagnosticReportFormat.Normalize(format);
        IDiagnosticReportContentExporter? exporter = _exporters.FirstOrDefault(candidate =>
            string.Equals(candidate.Format, normalized, StringComparison.OrdinalIgnoreCase));
        if (exporter is null) return null;

        DiagnosticReportExportDocument document = DiagnosticReportExportDocumentFactory.Create(request);
        return new DiagnosticReportRenderedContent(
            exporter.Format,
            exporter.ContentType,
            exporter.Render(request.Labels, document));
    }
}
