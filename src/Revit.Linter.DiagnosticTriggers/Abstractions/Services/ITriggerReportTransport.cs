using Revit.Linter.DiagnosticTriggers.Abstractions.Models;

namespace Revit.Linter.DiagnosticTriggers.Abstractions.Services;

/// <summary>Sends one rendered trigger report to a remote destination.</summary>
public interface ITriggerReportTransport
{
    /// <summary>Sends the report to the destination URL.</summary>
    /// <param name="upload">The rendered report and its destination.</param>
    /// <param name="cancellationToken">Cancels the transfer.</param>
    /// <returns>A task that completes when the destination accepts the report.</returns>
    Task SendAsync(TriggerReportUpload upload, CancellationToken cancellationToken = default);
}
