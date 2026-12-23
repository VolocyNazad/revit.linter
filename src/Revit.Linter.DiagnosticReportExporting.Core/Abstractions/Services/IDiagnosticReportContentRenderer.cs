using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;

namespace Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

/// <summary>Renders a diagnostic report in memory without writing a file.</summary>
public interface IDiagnosticReportContentRenderer
{
    /// <summary>Renders the report in one supported format.</summary>
    /// <param name="request">The findings, filters, labels and environment versions to render.</param>
    /// <param name="format">The report format identifier, for example <c>html</c>, <c>csv</c>, <c>json</c> or <c>yaml</c>.</param>
    /// <returns>The rendered report, or <see langword="null"/> when the format is not supported.</returns>
    DiagnosticReportRenderedContent? Render(DiagnosticReportExportRequest request, string format);
}
