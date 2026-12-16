using Microsoft.Extensions.Logging;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Services;
using Revit.Linter.ElementIgnoring.Abstractions.Services;
using System.Diagnostics;

namespace Revit.Linter.Diagnostic.Services;

/// <summary>Executes one diagnostic of a run and records its timing, failure and findings.</summary>
/// <remarks>
/// A full and an incremental run share these steps, so both report and measure a diagnostic the same way.
/// The caller decides which diagnostics reach a step and where its findings go.
/// </remarks>
internal static class DiagnosticRunSteps
{
    /// <summary>Executes one document diagnostic.</summary>
    /// <param name="registration">The registration of the diagnostic.</param>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="ignoredElements">The ignore list resolved for the run.</param>
    /// <param name="options">What the run measures and records.</param>
    /// <param name="reportSender">Receives the findings.</param>
    /// <param name="runDurationStore">Keeps the duration the checks pane shows.</param>
    /// <param name="logger">Writes the duration and the failure.</param>
    /// <param name="cancellationToken">The token that asks the run to stop.</param>
    /// <returns><see langword="true"/> when the diagnostic did not throw.</returns>
    public static bool ExecuteDocument(
        DocumentDiagnosticRegistration registration,
        Document document,
        IIgnoredElements ignoredElements,
        DiagnosticRunOptions options,
        IDiagnosticReportSender reportSender,
        IDiagnosticRunDurationStore runDurationStore,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        bool completed = true;
        Stopwatch stopwatch = Stopwatch.StartNew();
        bool ran = false;
        try
        {
            ran = RunDocument(registration, document, ignoredElements, options.IgnoredMode, reportSender);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            ReportFailure(document, registration.Identity.Code, exception, reportSender, logger);
            completed = false;
        }

        if (options.LogDurations && registration.State.IsEnabled)
            DiagnosticRunMetrics.LogDocumentDiagnostic(
                logger, registration.Identity.Code, stopwatch.ElapsedMilliseconds);
        if (options.RecordRunDurations && ran)
            runDurationStore.Record(document.Title, registration.Identity.Code, stopwatch.Elapsed);

        return completed;
    }

    /// <summary>Executes one element diagnostic over the collected elements.</summary>
    /// <param name="registration">The registration of the diagnostic.</param>
    /// <param name="document">The document to diagnose.</param>
    /// <param name="elements">The elements to check.</param>
    /// <param name="view">The optional view context.</param>
    /// <param name="ignoredElements">The ignore list resolved for the run.</param>
    /// <param name="options">What the run measures and records.</param>
    /// <param name="reportSender">Receives the findings.</param>
    /// <param name="runDurationStore">Keeps the duration the checks pane shows.</param>
    /// <param name="logger">Writes the duration and the failure.</param>
    /// <param name="cancellationToken">The token that asks the run to stop.</param>
    /// <param name="progress">
    /// Receives the visited and total element counts while the diagnostic runs, or <see langword="null"/> when
    /// the caller needs no progress.
    /// </param>
    /// <returns><see langword="true"/> when the diagnostic did not throw.</returns>
    public static bool ExecuteElement(
        ElementDiagnosticRegistration registration,
        Document document,
        IReadOnlyList<Element> elements,
        View? view,
        IIgnoredElements ignoredElements,
        DiagnosticRunOptions options,
        IDiagnosticReportSender reportSender,
        IDiagnosticRunDurationStore runDurationStore,
        ILogger logger,
        CancellationToken cancellationToken,
        Action<int, int>? progress = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        bool completed = true;
        Stopwatch stopwatch = Stopwatch.StartNew();
        var statistics = new ElementDiagnosticRunStatistics();

        // A full run hands the findings of a diagnostic to the report as one batch instead of one
        // notification per finding. The batch is sent whether the diagnostic finished or failed, so
        // every finding produced before a failure still reaches the report, and it is sent before the
        // failure is reported, which keeps the order the reports had when they were sent one by one.
        // An incremental run produces a handful of findings and keeps sending them immediately.
        List<DiagnosticReport>? batch = options.BatchReports ? [] : null;
        Exception? failure = null;
        bool ran = false;
        try
        {
            ran = RunElement(
                registration, document, elements, view, ignoredElements, options.IgnoredMode, statistics, batch,
                reportSender, cancellationToken, progress);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        if (batch is { Count: > 0 })
        {
            long publishStarted = Stopwatch.GetTimestamp();
            try
            {
                reportSender.SendMany(batch);
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }

            statistics.PublishTicks += Stopwatch.GetTimestamp() - publishStarted;
        }

        if (failure is not null)
        {
            ReportFailure(document, registration.Identity.Code, failure, reportSender, logger);
            completed = false;
        }

        // Checking covers the diagnostic itself, and publishing covers handing each finding to the
        // report, which updates the report view. The ignore list and the rule filter are timed apart
        // because both run for every element of the document, whichever diagnostic is active.
        if (options.LogDurations && registration.State.IsEnabled)
            DiagnosticRunMetrics.LogElementDiagnostic(
                logger,
                registration.Identity.Code,
                stopwatch.ElapsedMilliseconds,
                statistics);
        if (options.RecordRunDurations && ran)
            runDurationStore.Record(document.Title, registration.Identity.Code, stopwatch.Elapsed);

        return completed;
    }

    /// <summary>Publishes a failed diagnostic as an error report under its code.</summary>
    /// <param name="document">The document the diagnostic checked.</param>
    /// <param name="diagnosticCode">The code of the failed diagnostic.</param>
    /// <param name="exception">The failure.</param>
    /// <param name="reportSender">Receives the failure report.</param>
    /// <param name="logger">Writes the failure.</param>
    public static void ReportFailure(
        Document document,
        string diagnosticCode,
        Exception exception,
        IDiagnosticReportSender reportSender,
        ILogger logger)
    {
        logger.LogError(exception, "Diagnostic {DiagnosticCode} failed", diagnosticCode);
        reportSender.Send(new DiagnosticReport(
            diagnosticCode,
            DiagnosticSeverity.Error,
            document,
            new DiagnosticReportMessage(
                DiagnosticLocalizations.GetString("diagnosticFailed_message"),
                ("error", exception.Message)),
            document));
    }

    // The first failure stops the remaining elements of the same diagnostic: a faulty rule would otherwise
    // repeat the same error for every element. The returned flag tells the caller whether the diagnostic
    // actually ran, so the checks pane ignores a disabled, filtered or ignored diagnostic.
    private static bool RunElement(
        ElementDiagnosticRegistration registration,
        Document document,
        IReadOnlyList<Element> elements,
        View? view,
        IIgnoredElements ignoredElements,
        DiagnosticIgnoredMode ignoredMode,
        ElementDiagnosticRunStatistics statistics,
        List<DiagnosticReport>? batch,
        IDiagnosticReportSender reportSender,
        CancellationToken cancellationToken,
        Action<int, int>? progress)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!registration.State.IsEnabled || !registration.DocumentFilter.IsRelevantFor(document)) return false;

        bool documentIgnored = ignoredElements.IsDocumentIgnored(registration.Identity.Code);

        // A document-level ignore suppresses the whole diagnostic in a regular run, so its elements
        // are not even visited. An ignored-only run visits only diagnostics that have something to show.
        if (ignoredMode == DiagnosticIgnoredMode.Skip && documentIgnored) return false;
        if (ignoredMode == DiagnosticIgnoredMode.IgnoredOnly
            && !documentIgnored
            && !ignoredElements.HasIgnoredElements(registration.Identity.Code))
            return false;

        foreach (Element element in elements)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // The rule filter goes first: it rejects most elements almost for free, while the ignore
            // list has to read the element, so only the elements the rule applies to are asked about it.
            statistics.VisitedCount++;
            progress?.Invoke(statistics.VisitedCount, elements.Count);
            long filterStarted = Stopwatch.GetTimestamp();
            bool isRelevant = registration.Filter.IsRelevantFor(document, element);
            long ignoreStarted = Stopwatch.GetTimestamp();
            statistics.FilterTicks += ignoreStarted - filterStarted;
            if (!isRelevant) continue;

            bool isIgnored = documentIgnored || ignoredElements.IsIgnored(registration.Identity.Code, element);
            statistics.IgnoreTicks += Stopwatch.GetTimestamp() - ignoreStarted;
            if (isIgnored)
            {
                if (ignoredMode == DiagnosticIgnoredMode.Skip)
                {
                    statistics.IgnoredCount++;
                    continue;
                }
                statistics.IgnoredCount++;
            }
            else if (ignoredMode == DiagnosticIgnoredMode.IgnoredOnly)
            {
                continue;
            }

            statistics.CheckedCount++;
            (IReadOnlyList<DiagnosticFeedback> feedbacks, double duration) = DiagnosticRunMetrics.Measure(
                (registration, document, view, element, cancellationToken),
                static state => state.registration.Diagnostic is ICancellableElementDiagnostic cancellable
                    ? cancellable.Execute(
                        state.document, state.view, state.element, state.cancellationToken)
                    : state.registration.Diagnostic.Execute(state.document, state.view, state.element));
            statistics.CheckMilliseconds += duration;

            // One element can produce several findings: each invalid result becomes its own report
            // row, while a check that reports the element as clean contributes none. The indexed loop
            // avoids boxing an enumerator of the IReadOnlyList interface on every checked element.
            for (int feedbackIndex = 0; feedbackIndex < feedbacks.Count; feedbackIndex++)
            {
                DiagnosticFeedback feedback = feedbacks[feedbackIndex];
                if (feedback.Verdict == DiagnosticVerdict.Valid) continue;

                statistics.FindingCount++;
                long publishStarted = Stopwatch.GetTimestamp();
                ElementDiagnosticId identity = registration.Identity;
                DiagnosticReport report = new(
                    identity.Code,
                    registration.State.Severity,
                    document,
                    new DiagnosticReportMessage(feedback.MessageFormat ?? identity.MessageFormat, CreateMessageArguments(
                        feedback,
                        ("duration", duration),
                        ("elementId", element.Id),
                        ("elementName", element.Name))),
                    element,
                    feedback.AdditionalTargetDependencies ?? [],
                    identity.IsObsolete,
                    identity.ObsoleteDescription,
                    isIgnored,
                    isIgnored && documentIgnored);
                if (batch is null)
                    reportSender.Send(report);
                else
                    batch.Add(report);
                statistics.PublishTicks += Stopwatch.GetTimestamp() - publishStarted;
            }
        }

        return true;
    }

    // The returned flag tells the caller whether the diagnostic actually ran: a disabled, filtered or
    // ignored diagnostic must not report the near-zero time of its own guard check to the checks pane.
    private static bool RunDocument(
        DocumentDiagnosticRegistration registration,
        Document document,
        IIgnoredElements ignoredElements,
        DiagnosticIgnoredMode ignoredMode,
        IDiagnosticReportSender reportSender)
    {
        if (!registration.State.IsEnabled || !registration.Filter.IsRelevantFor(document)) return false;
        bool documentIgnored = ignoredElements.IsDocumentIgnored(registration.Identity.Code);
        if (ignoredMode == DiagnosticIgnoredMode.Skip && documentIgnored) return false;
        if (ignoredMode == DiagnosticIgnoredMode.IgnoredOnly && !documentIgnored) return false;

        (DiagnosticFeedback[] feedbacks, double duration) = DiagnosticRunMetrics.Measure(
            (registration, document),
            static state => state.registration.Diagnostic.Execute(state.document).ToArray());

        foreach (DiagnosticFeedback feedback in feedbacks)
        {
            if (feedback.Verdict == DiagnosticVerdict.Valid) continue;

            DocumentDiagnosticId identity = registration.Identity;
            reportSender.Send(new DiagnosticReport(
                identity.Code,
                registration.State.Severity,
                document,
                new DiagnosticReportMessage(feedback.MessageFormat ?? identity.MessageFormat, CreateMessageArguments(
                    feedback, ("duration", duration), ("documentTitle", document.Title))),
                document,
                feedback.AdditionalTargetDependencies,
                identity.IsObsolete,
                identity.ObsoleteDescription,
                documentIgnored,
                documentIgnored));
        }

        return true;
    }

    private static (string, object)[] CreateMessageArguments(
        DiagnosticFeedback feedback,
        params (string Name, object Value)[] standardArguments)
    {
        if (feedback.AdditionalMessageArguments is not { Count: > 0 } additionalArguments)
            return standardArguments;

        var result = new (string, object)[standardArguments.Length + additionalArguments.Count];
        standardArguments.CopyTo(result, 0);
        int index = standardArguments.Length;
        foreach (KeyValuePair<string, object> pair in additionalArguments)
            result[index++] = (pair.Key, pair.Value);
        return result;
    }
}
