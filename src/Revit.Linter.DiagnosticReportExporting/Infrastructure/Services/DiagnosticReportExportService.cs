using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

internal sealed class DiagnosticReportExportService(
    IDiagnosticReportExportWriter writer,
    ISaveFileDialogService saveFileDialogService) : IDiagnosticReportExportService
{
    public DiagnosticReportExportResult Export(DiagnosticReportExportRequest request)
    {
        IReadOnlyList<IDiagnosticReportExporter> exporters = writer.Exporters;
        if (exporters.Count == 0)
            return new(false, null, null);

        SaveFileDialogResult dialog = saveFileDialogService.ShowSaveDialog(new SaveFileDialogOptions(
            writer.SuggestFileName(request),
            exporters[0].Extension,
            exporters.Select(exporter => exporter.Filter).ToArray()));

        if (!dialog.Confirmed)
            return new(false, null, null);

        int exporterIndex = dialog.FilterIndex - 1;
        IDiagnosticReportExporter exporter = exporterIndex >= 0 && exporterIndex < exporters.Count
            ? exporters[exporterIndex]
            : exporters[0];
        return writer.Write(request, dialog.FileName, exporter);
    }
}
