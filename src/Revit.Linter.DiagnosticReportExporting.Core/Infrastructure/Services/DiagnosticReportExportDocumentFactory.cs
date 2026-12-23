using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

/// <summary>Builds the versioned export document shared by file and content exporters.</summary>
internal static class DiagnosticReportExportDocumentFactory
{
    private const string SchemaVersion = "1.1";
    private const string AllDocumentsScope = "AllDocuments";
    private const string DocumentScope = "Document";

    /// <summary>Creates the export document for one request.</summary>
    /// <param name="request">The findings, metadata and labels to export.</param>
    /// <returns>The export document.</returns>
    public static DiagnosticReportExportDocument Create(DiagnosticReportExportRequest request) =>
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
                    request.States),
                request.TotalItemCount,
                request.Items.Count),
            request.Items);

    /// <summary>Gets the document title shown in the export metadata.</summary>
    /// <param name="request">The export request.</param>
    /// <returns>The target document title or the all-documents label.</returns>
    public static string GetDocumentTitle(DiagnosticReportExportRequest request) =>
        string.IsNullOrWhiteSpace(request.TargetDocumentTitle)
            ? request.Labels.AllDocumentsText
            : request.TargetDocumentTitle!;
}
