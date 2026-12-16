using Microsoft.Extensions.Logging;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Services;
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Linter.ElementIgnoring.Abstractions.Services;

namespace Revit.Linter.Diagnostic.Services;

internal sealed class DiagnosticService(
        IDiagnosticReportSender diagnosticReportSender,
        IDiagnosticCatalog diagnosticCatalog,
        IIgnoreElementDetector ignoreElementDetector,
        IDocumentQueryService documentQueries,
        IDiagnosticRunDurationStore runDurationStore,
        ILogger<DiagnosticService> logger)
    : IDiagnosticService
{
    public DiagnosticServiceResult Execute(
        Document document, IEnumerable<ElementId> elementIds, View? view = null,
        bool includeDocumentDiagnostics = true, bool includeIgnored = false)
        => ExecuteSafely(document, () =>
        {
            using IDiagnosticCatalogSnapshotLease lease = diagnosticCatalog.AcquireSnapshot();
            DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
            DiagnosticRunOptions options = includeIgnored
                ? DiagnosticRunOptions.IncrementalIncludingIgnored
                : DiagnosticRunOptions.Incremental;
            // A selected element can disappear before the run starts, for example after an undo or a
            // synchronize; the deleted id must not turn into a null element inside every diagnostic.
            Element[] elements = elementIds
                .Select(elementId => document.GetElement(elementId))
                .OfType<Element>()
                .ToArray();
            bool documentDiagnosticsCompleted = !includeDocumentDiagnostics
                || RunDocumentDiagnostics(snapshot, document, options, diagnosticReportSender);
            bool elementDiagnosticsCompleted = RunElementDiagnostics(
                snapshot, document, elements, view, options, diagnosticReportSender);
            return documentDiagnosticsCompleted && elementDiagnosticsCompleted;
        });

    public DiagnosticServiceResult Execute(Document document, View? view = null)
    {
        // Drops what incremental runs counted, so the statistics logged below describe this run only.
        documentQueries.TakeStatistics();

        DiagnosticRun? run = null;
        try
        {
            run = CreateRun(document, view, DiagnosticRunOptions.Full, diagnosticReportSender);
            while (!run.IsCompleted) run.ExecuteNextStep();
            return run.Result;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected failure while running diagnostics for {DocumentTitle}", document.Title);
            return DiagnosticServiceResult.Failed;
        }
        finally
        {
            DiagnosticRunMetrics.LogQueryStatistics(logger, documentQueries);
            run?.Dispose();
        }
    }

    public IDiagnosticRun CreateRun(Document document, View? view = null, bool includeIgnored = false)
        => CreateRun(
            document,
            view,
            includeIgnored ? DiagnosticRunOptions.FullIncludingIgnored : DiagnosticRunOptions.Full,
            diagnosticReportSender);

    private DiagnosticRun CreateRun(
        Document document, View? view, DiagnosticRunOptions options, IDiagnosticReportSender reportSender)
        => new(
            document,
            view,
            options,
            diagnosticCatalog,
            ignoreElementDetector,
            reportSender,
            runDurationStore,
            documentQueries,
            logger);

    public DiagnosticServiceResult ExecuteDocumentDiagnostics(Document document, bool includeIgnored = false)
        => ExecuteSafely(document, () =>
        {
            using IDiagnosticCatalogSnapshotLease lease = diagnosticCatalog.AcquireSnapshot();
            return RunDocumentDiagnostics(
                lease.Snapshot,
                document,
                includeIgnored ? DiagnosticRunOptions.IncrementalIncludingIgnored : DiagnosticRunOptions.Incremental,
                diagnosticReportSender);
        });

    public DiagnosticCollection Collect(Document document, View? view = null)
    {
        var collector = new CollectingDiagnosticReportSender();
        try
        {
            using DiagnosticRun run = CreateRun(
                document, view, DiagnosticRunOptions.Collected, collector);
            while (!run.IsCompleted) run.ExecuteNextStep();
            return new DiagnosticCollection(run.Result, collector.Reports);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected failure while running diagnostics for {DocumentTitle}", document.Title);
            return new DiagnosticCollection(DiagnosticServiceResult.Failed, collector.Reports);
        }
    }

    public DiagnosticCollection CollectIgnored(Document document, View? view = null)
    {
        var collector = new CollectingDiagnosticReportSender();
        try
        {
            using DiagnosticRun run = CreateRun(
                document, view, DiagnosticRunOptions.IgnoredOnly, collector);
            while (!run.IsCompleted) run.ExecuteNextStep();
            return new DiagnosticCollection(run.Result, collector.Reports);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex, "Unexpected failure while collecting ignored diagnostics for {DocumentTitle}", document.Title);
            return new DiagnosticCollection(DiagnosticServiceResult.Failed, collector.Reports);
        }
    }

    private DiagnosticServiceResult ExecuteSafely(Document document, Func<bool> execute)
    {
        try
        {
            return execute() ? DiagnosticServiceResult.Success : DiagnosticServiceResult.Failed;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected failure while running diagnostics for {DocumentTitle}", document.Title);
            return DiagnosticServiceResult.Failed;
        }
    }

    private bool RunDocumentDiagnostics(
        DiagnosticCatalogSnapshot snapshot,
        Document document,
        DiagnosticRunOptions options,
        IDiagnosticReportSender reportSender)
    {
        bool completed = true;
        // Resolved once for the run, like the element path below.
        IIgnoredElements ignoredElements = ignoreElementDetector.GetIgnoredElements(document);
        foreach (DocumentDiagnosticRegistration registration in snapshot.DocumentDiagnostics)
        {
            // A live refresh must not pay for a diagnostic the user starts explicitly.
            if (options.SkipOnDemand && registration.Identity.RunsOnDemand) continue;
            if (!DiagnosticRunSteps.ExecuteDocument(
                    registration, document, ignoredElements, options, reportSender, runDurationStore, logger,
                    CancellationToken.None))
                completed = false;
        }

        return completed;
    }

    // Durations are logged only for full runs: an incremental run after an element change happens on
    // every edit and would flood the log with one line per diagnostic.
    private bool RunElementDiagnostics(
        DiagnosticCatalogSnapshot snapshot,
        Document document,
        IReadOnlyList<Element> elements,
        View? view,
        DiagnosticRunOptions options,
        IDiagnosticReportSender reportSender)
    {
        bool completed = true;

        // Resolved once for the run: asking the detector per element would resolve the document and
        // look its ignore information up again for every element of every diagnostic.
        IIgnoredElements ignoredElements = ignoreElementDetector.GetIgnoredElements(document);

        foreach (ElementDiagnosticRegistration registration in snapshot.ElementDiagnostics)
        {
            // A live refresh must not pay for a diagnostic the user starts explicitly: a probe that
            // changes the document and rebuilds its geometry would run again after every edit.
            if (options.SkipOnDemand && registration.Identity.RunsOnDemand) continue;
            if (!DiagnosticRunSteps.ExecuteElement(
                    registration, document, elements, view, ignoredElements, options, reportSender,
                    runDurationStore, logger, CancellationToken.None))
                completed = false;
        }

        return completed;
    }
}
