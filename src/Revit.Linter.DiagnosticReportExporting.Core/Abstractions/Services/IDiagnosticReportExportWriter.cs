using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;

namespace Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

/// <summary>
/// Writes a diagnostic report to a caller-chosen file without user interaction.
/// </summary>
/// <remarks>
/// The interactive add-in export chooses the file through a save dialog and then calls this writer.
/// A headless caller, such as an editor or a script, supplies the path itself, so the report formats
/// stay available without WPF.
/// </remarks>
public interface IDiagnosticReportExportWriter
{
    /// <summary>Gets the registered exporters in registration order; the first one is the default.</summary>
    IReadOnlyList<IDiagnosticReportExporter> Exporters { get; }

    /// <summary>
    /// Builds the suggested file name for a report, without an extension.
    /// </summary>
    /// <param name="request">The findings, filters and labels to export.</param>
    /// <returns>The document title with the export timestamp, safe for a file name.</returns>
    string SuggestFileName(DiagnosticReportExportRequest request);

    /// <summary>
    /// Writes the report to the specified file.
    /// </summary>
    /// <param name="request">The findings, filters, labels and environment versions to export.</param>
    /// <param name="fileName">The file path to write; its directory must already exist.</param>
    /// <param name="exporter">
    /// The exporter to use, or <see langword="null"/> to choose the exporter by the file extension.
    /// </param>
    /// <returns>
    /// The export outcome; <see cref="DiagnosticReportExportResult.Completed"/> is <see langword="false"/>
    /// when no exporter is registered or none matches the file extension.
    /// </returns>
    /// <remarks>
    /// The written file uses the exporter extension, so a caller may pass a file name with another
    /// extension. The call writes to the file system and does not open the resulting file.
    /// </remarks>
    DiagnosticReportExportResult Write(
        DiagnosticReportExportRequest request,
        string fileName,
        IDiagnosticReportExporter? exporter = null);
}
