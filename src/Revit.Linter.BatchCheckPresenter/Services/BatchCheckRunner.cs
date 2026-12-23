using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.Exceptions;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.BatchCheckPresenter.Abstractions.Models;
using Revit.Linter.BatchCheckPresenter.Abstractions.Services;
using Revit.Linter.ReportMessaging;

namespace Revit.Linter.BatchCheckPresenter.Services;

/// <summary>Checks selected family files in the running Revit session.</summary>
/// <remarks>
/// Revit opens a document into memory without showing it, so the user keeps working while the batch runs.
/// Each file is opened, checked and closed in one idle step; the next file waits for the next step, so the
/// window can report progress and the user can cancel between files. The documents are closed without a
/// save, so neither the selected files nor the ignore lists inside them change on disk.
/// </remarks>
internal sealed class BatchCheckRunner(
        IRevitStepScheduler stepScheduler,
        IRevitDocumentHost documentHost,
        IDocumentEventSuppression documentEventSuppression,
        IDiagnosticService diagnosticService,
        IDiagnosticCatalog diagnosticCatalog,
        IDiagnosticRunGate runGate,
        ILogger<BatchCheckRunner> logger)
    : IBatchCheckRunner
{
    // The same link provider the report rows use, so a batch report reads like the pane report.
    private static readonly Func<object?, IReadOnlyList<ReportLink>?> LinkProvider =
        static value => ReportLinks.TryGetLinks<ElementId>(value, static id => id.ToString());

    // The report row of a file the batch did not check: a skipped file is a message, an unreadable one an error.
    public const string Code = "BATCH";

    private Document? _batchDocument;

    public async Task<IReadOnlyList<BatchCheckFileResult>> CheckAsync(
        IReadOnlyList<string> filePaths,
        IProgress<BatchCheckFileResult>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (filePaths.Count == 0) return [];

        using IDisposable runLease = runGate.Enter();
        BatchCheckPreparation preparation = await PrepareAsync(filePaths, cancellationToken);
        List<BatchCheckFileResult> results = [with(capacity: preparation.Plan.Count)];

        // Revit shows a warning dialog while a family opens and during the checks; a dialog blocks the
        // batch until someone closes it, so the whole batch runs with the warnings of its own documents
        // suppressed. The event belongs to the Revit application, so subscribing and unsubscribing happen
        // in a Revit step, not on the thread that started the batch.
        await SetFailureSuppressionAsync(subscribe: true, cancellationToken);
        try
        {
            foreach (BatchCheckFilePlan entry in preparation.Plan)
            {
                if (cancellationToken.IsCancellationRequested) break;

                BatchCheckFileResult result;
                if (entry.SkipReason != BatchCheckSkipReason.None)
                {
                    result = new BatchCheckFileResult(
                        entry.FilePath,
                        BatchCheckFileStatus.Skipped,
                        string.Empty,
                        [CreateSkipFinding(entry.SkipReason)],
                        entry.SkipReason,
                        null);
                }
                else
                {
                    BatchCheckFileResult? fileResult = null;
                    await stepScheduler.RunAsync(() => fileResult = CheckFile(entry.FilePath, preparation.TagsByCode),
                        cancellationToken);
                    result = fileResult!;
                }

                results.Add(result);
                progress?.Report(result);
            }
        }
        finally
        {
            await SetFailureSuppressionAsync(subscribe: false, CancellationToken.None);
            _batchDocument = null;
        }

        return results;
    }

    private async Task SetFailureSuppressionAsync(bool subscribe, CancellationToken cancellationToken)
    {
        try
        {
            await stepScheduler.RunAsync(
                () =>
                {
                    if (subscribe) documentHost.Application.FailuresProcessing += OnFailuresProcessing;
                    else documentHost.Application.FailuresProcessing -= OnFailuresProcessing;
                },
                cancellationToken);
        }
        catch (System.OperationCanceledException)
        {
            // The user stopped the batch before the step ran; the final step still unsubscribes.
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Failed to {Action} the batch-check failure suppression",
                subscribe ? "start" : "stop");
        }
    }

    // Both the open documents and the tag index belong to the Revit session, so they are read in one idle
    // step before the first file opens.
    private async Task<BatchCheckPreparation> PrepareAsync(
        IReadOnlyList<string> filePaths, CancellationToken cancellationToken)
    {
        (string PathName, string Title)[] openDocuments = [];
        Dictionary<string, IReadOnlyList<string>> tagsByCode = [];
        await stepScheduler.RunAsync(
            () =>
            {
                openDocuments = [.. documentHost.Application.Documents
                    .Cast<Document>()
                    .Select(document => (document.PathName, document.Title))];
                tagsByCode = ReadTagsByCode();
            },
            cancellationToken);

        return new BatchCheckPreparation([.. BatchCheckPlan.Create(filePaths, openDocuments)], tagsByCode);
    }

    private Dictionary<string, IReadOnlyList<string>> ReadTagsByCode()
    {
        using IDiagnosticCatalogSnapshotLease lease = diagnosticCatalog.AcquireSnapshot();
        DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
        var tagsByCode = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach ((string code, IReadOnlyList<string> tags) in snapshot.ElementDiagnostics
                     .Select(registration => (registration.Identity.Code, registration.Identity.Tags)))
            tagsByCode[code] = tags;
        foreach ((string code, IReadOnlyList<string> tags) in snapshot.DocumentDiagnostics
                     .Select(registration => (registration.Identity.Code, registration.Identity.Tags)))
            tagsByCode[code] = tags;
        return tagsByCode;
    }

    private BatchCheckFileResult CheckFile(
        string filePath,
        IReadOnlyDictionary<string, IReadOnlyList<string>> tagsByCode)
    {
        // The opened document belongs to the batch, not to the user: the panes, the document selector and a
        // guided session must not react to it.
        using IDisposable suppression = documentEventSuppression.Suppress();

        Document? document = null;
        string documentTitle = string.Empty;
        try
        {
            _batchDocument = null;
            document = documentHost.Application.OpenDocumentFile(filePath);
            _batchDocument = document;
            documentTitle = document.Title;

            if (!document.IsFamilyDocument)
            {
                return new BatchCheckFileResult(
                    filePath,
                    BatchCheckFileStatus.Skipped,
                    documentTitle,
                    [CreateSkipFinding(BatchCheckSkipReason.NotFamilyDocument)],
                    BatchCheckSkipReason.NotFamilyDocument,
                    null);
            }

            DiagnosticCollection collection = diagnosticService.Collect(document);
            BatchCheckFinding[] findings = [.. collection.Reports.Select(report => CreateFinding(report, tagsByCode))];
            return new BatchCheckFileResult(
                filePath, BatchCheckFileStatus.Completed, documentTitle, findings, BatchCheckSkipReason.None, null);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Batch check failed for {FilePath}", filePath);
            return new BatchCheckFileResult(
                filePath,
                BatchCheckFileStatus.Failed,
                documentTitle,
                [CreateFailureFinding(exception)],
                BatchCheckSkipReason.None,
                exception.Message);
        }
        finally
        {
            Close(document, filePath);
            _batchDocument = null;
        }
    }

    // Revit raises the event for the file that opens and for every transaction of its check. A warning would
    // show a dialog that stops the batch until someone closes it; an error rolls the open or the transaction
    // back, so the file is reported as failed instead. The user's own document is left alone.
    private void OnFailuresProcessing(object? sender, FailuresProcessingEventArgs args)
    {
        FailuresAccessor accessor = args.GetFailuresAccessor();
        if (_batchDocument is not null && !ReferenceEquals(accessor.GetDocument(), _batchDocument)) return;

        accessor.DeleteAllWarnings();
        if (accessor.GetSeverity() != FailureSeverity.Error)
        {
            args.SetProcessingResult(FailureProcessingResult.Continue);
            return;
        }

        FailureHandlingOptions options = accessor.GetFailureHandlingOptions();
        options.SetClearAfterRollback(true);
        accessor.SetFailureHandlingOptions(options);
        args.SetProcessingResult(FailureProcessingResult.ProceedWithRollBack);
    }

    // The document is opened only for the check, so a failed check must not leave it in the session either.
    private void Close(Document? document, string filePath)
    {
        if (document is null) return;

        try
        {
            if (document.IsValidObject && !document.Close(false))
                logger.LogWarning("Revit did not close the batch-check document {FilePath}", filePath);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to close the batch-check document {FilePath}", filePath);
        }
    }

    private static BatchCheckFinding CreateSkipFinding(BatchCheckSkipReason reason)
        => new(
            Code,
            DiagnosticSeverity.Message,
            reason switch
            {
                BatchCheckSkipReason.AlreadyOpen => BatchCheckLocalizations.GetString("reportSkippedAlreadyOpen_message"),
                BatchCheckSkipReason.SameNameOpen => BatchCheckLocalizations.GetString("reportSkippedSameName_message"),
                BatchCheckSkipReason.NotFamilyDocument => BatchCheckLocalizations.GetString("reportSkippedNotFamily_message"),
                _ => string.Empty,
            },
            DateTime.Now,
            false,
            null,
            null,
            [],
            DiagnosticTags.None);

    private static BatchCheckFinding CreateFailureFinding(Exception exception)
        => new(
            Code,
            DiagnosticSeverity.Error,
            BatchCheckLocalizations.GetString(
                "reportFailure_message",
                string.IsNullOrWhiteSpace(exception.Message)
                    ? BatchCheckLocalizations.GetString("unknownError_text")
                    : exception.Message),
            DateTime.Now,
            false,
            null,
            null,
            [],
            DiagnosticTags.None);

    private static BatchCheckFinding CreateFinding(
        DiagnosticReport report, IReadOnlyDictionary<string, IReadOnlyList<string>> tagsByCode)
    {
        Dictionary<string, object> args = report.Message.Args.ToDictionary(pair => pair.Item1, pair => pair.Item2);
        return new BatchCheckFinding(
            report.Code,
            report.Severity,
            ReportMessageParser.Parse(report.Message.Format, args, LinkProvider).Text,
            report.Created,
            report.IsObsolete,
            string.IsNullOrWhiteSpace(report.ObsoleteDescription) ? null : report.ObsoleteDescription,
            TryGetElementId(report.Target as Element)?.ToString(),
            report.TargetDependencies?
                .OfType<Element>()
                .Select(TryGetElementId)
                .OfType<ElementId>()
                .Select(elementId => elementId.ToString())
                .ToArray() ?? [],
            tagsByCode.TryGetValue(report.Code, out IReadOnlyList<string>? tags) ? tags : DiagnosticTags.None);
    }

    // A report can outlive its target: an element deleted or undone after the check leaves a stale
    // reference whose Id getter throws instead of returning a value.
    private static ElementId? TryGetElementId(Element? element)
    {
        if (element is null) return null;

        try
        {
            return element.IsValidObject ? element.Id : null;
        }
        catch (InvalidObjectException)
        {
            return null;
        }
    }

    private sealed record BatchCheckPreparation(
        IReadOnlyList<BatchCheckFilePlan> Plan,
        IReadOnlyDictionary<string, IReadOnlyList<string>> TagsByCode);
}
