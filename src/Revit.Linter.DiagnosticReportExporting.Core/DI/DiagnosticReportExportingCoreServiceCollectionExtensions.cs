using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;
using Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

namespace Revit.Linter.DiagnosticReportExporting.DI;

/// <summary>
/// Registers the headless report exporter and writer.
/// </summary>
public static class DiagnosticReportExportingCoreServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds the report exporters and the writer that saves a report to a caller-chosen path.
        /// </summary>
        /// <returns>The service collection for registration chaining.</returns>
        public IServiceCollection AddDiagnosticReportExportingCoreModule() => services
            .AddSingleton<IDiagnosticReportExporter, CsvDiagnosticReportExporter>()
            .AddSingleton<IDiagnosticReportExporter, JsonDiagnosticReportExporter>()
            .AddSingleton<IDiagnosticReportExporter, YamlDiagnosticReportExporter>()
            .AddSingleton<IDiagnosticReportExporter, HtmlDiagnosticReportExporter>()
            .AddSingleton<IDiagnosticReportExportWriter, DiagnosticReportExportWriter>()
            .AddSingleton<IDiagnosticReportContentRenderer, DiagnosticReportContentRenderer>();
    }
}
