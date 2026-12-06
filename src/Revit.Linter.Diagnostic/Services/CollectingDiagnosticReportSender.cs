using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Services;

namespace Revit.Linter.Diagnostic.Services;

/// <summary>Keeps the findings of one run for a caller that publishes nothing.</summary>
/// <remarks>
/// The batch check builds a report file from the findings of saved documents, so the findings must not reach
/// the report panes of the active document. The order of the findings is the order the run produced them.
/// </remarks>
internal sealed class CollectingDiagnosticReportSender : IDiagnosticReportSender
{
    private readonly List<DiagnosticReport> _reports = [];

    /// <summary>Gets the findings collected so far.</summary>
    public IReadOnlyList<DiagnosticReport> Reports => _reports;

    public void Send(DiagnosticReport report) => _reports.Add(report);

    public void SendMany(IReadOnlyList<DiagnosticReport> reports) => _reports.AddRange(reports);
}
