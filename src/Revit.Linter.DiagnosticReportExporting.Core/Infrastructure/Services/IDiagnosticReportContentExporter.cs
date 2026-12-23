using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

/// <summary>Renders a report format without writing it to the file system.</summary>
internal interface IDiagnosticReportContentExporter
{
    /// <summary>Gets the canonical format identifier, for example <c>html</c> or <c>json</c>.</summary>
    string Format { get; }

    /// <summary>Gets the media type of the rendered UTF-8 bytes.</summary>
    string ContentType { get; }

    /// <summary>Renders the report document to bytes.</summary>
    /// <param name="labels">The cultures and localized texts the report is rendered with.</param>
    /// <param name="document">The versioned report document.</param>
    /// <returns>The rendered report bytes.</returns>
    byte[] Render(DiagnosticReportExportLabels labels, DiagnosticReportExportDocument document);
}
