using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Runs the checks of one trigger occurrence and exports its report.</summary>
internal sealed class TriggerRunExecutor(
    IDiagnosticService diagnosticService,
    IDiagnosticCatalog diagnosticCatalog,
    IPreviewMode previewMode,
    TriggerReportExporter reportExporter,
    ILogger<TriggerRunExecutor> logger)
{
    /// <summary>Collects the selected checks of the document and writes the report.</summary>
    /// <param name="trigger">The trigger whose checks and destinations are used.</param>
    /// <param name="document">The checked document.</param>
    /// <param name="now">The local moment of the run.</param>
    /// <param name="skipOnDemand">Whether checks marked as on-demand are skipped.</param>
    public void Execute(
        CompiledTrigger trigger,
        Document document,
        DateTimeOffset now,
        bool skipOnDemand)
    {
        if (!document.IsValidObject) return;

        try
        {
            IReadOnlyList<DiagnosticCheckCandidate> candidates;
            Dictionary<string, IReadOnlyList<string>> tagsByCode;
            using (IDiagnosticCatalogSnapshotLease lease = diagnosticCatalog.AcquireSnapshot())
            {
                DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
                tagsByCode = snapshot.ElementDiagnostics
                    .Select(registration => (IDiagnosticIdentity)registration.Identity)
                    .Concat(snapshot.DocumentDiagnostics.Select(registration => (IDiagnosticIdentity)registration.Identity))
                    .GroupBy(identity => identity.Code, StringComparer.Ordinal)
                    .ToDictionary(group => group.Key, group => group.First().Tags, StringComparer.Ordinal);

                candidates =
                [
                    .. snapshot.ElementDiagnostics.Select(registration => new DiagnosticCheckCandidate(
                        registration.Identity.Code,
                        registration.Identity.Tags,
                        registration.State.IsEnabled,
                        registration.Identity.IsPreview)),
                    .. snapshot.DocumentDiagnostics.Select(registration => new DiagnosticCheckCandidate(
                        registration.Identity.Code,
                        registration.Identity.Tags,
                        registration.State.IsEnabled,
                        registration.Identity.IsPreview)),
                ];
            }

            bool previewModeEnabled = previewMode.IsEnabled;
            DiagnosticCheckSelection selection = trigger.Checks.Select(candidates, previewModeEnabled);
            foreach (string warning in selection.Warnings)
                logger.LogWarning("Trigger '{TriggerName}': {Warning}", trigger.Name, warning);
            if (selection.IncludedCodes is { Count: 0 })
            {
                logger.LogInformation(
                    "Trigger '{TriggerName}' skipped the run because no enabled check matched its selection",
                    trigger.Name);
                return;
            }

            int selectedCheckCount = CountSelectedChecks(selection, candidates, previewModeEnabled);
            DiagnosticCollection collection = diagnosticService.Collect(
                document, null, selection.IncludedCodes, skipOnDemand);
            logger.LogInformation(
                "Trigger '{TriggerName}' checked {DocumentTitle} with {CheckCount} selected checks and found {FindingCount} findings (result: {Result})",
                trigger.Name,
                document.Title,
                selectedCheckCount,
                collection.Reports.Count,
                collection.Result);
            reportExporter.Export(trigger, document, collection, tagsByCode, now);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Trigger '{TriggerName}' failed while checking {DocumentTitle}",
                trigger.Name,
                document.Title);
        }
    }

    internal static int CountSelectedChecks(
        DiagnosticCheckSelection selection,
        IReadOnlyList<DiagnosticCheckCandidate> candidates,
        bool previewModeEnabled) =>
        selection.IncludedCodes?.Count
        ?? candidates.Count(candidate =>
            candidate.IsEnabled && (!candidate.IsPreview || previewModeEnabled));
}
