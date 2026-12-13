using Microsoft.Extensions.Logging;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using System.Diagnostics;

namespace Revit.Linter.ElementVisualization.Services;

/// <summary>Keeps the restore sessions of an applied pipeline and restores them in reverse order.</summary>
/// <remarks>
/// A session can fail to restore because its objects were deleted or undone; the store classifies
/// that expected case as restored, retains unexpected failures for a later retry, and reports a
/// repeated failure only once instead of on every trigger.
/// </remarks>
internal sealed class VisualizationRestoreSessions(
    string pipelineName,
    string diagnosticCode,
    ILogger logger)
{
    private readonly List<IRestoreSession> _sessions = [];
    private Document? _sessionDocument;
    private int _consecutiveRestoreFailures;

    /// <summary>Stores the sessions of a successful run.</summary>
    /// <param name="document">The document the sessions restore.</param>
    /// <param name="sessions">The sessions created by the applied steps.</param>
    public void Add(Document document, IEnumerable<IRestoreSession> sessions)
    {
        _sessions.AddRange(sessions);
        _sessionDocument = document;
        _consecutiveRestoreFailures = 0;
    }

    /// <summary>Restores every stored session in reverse order and drops the restored ones.</summary>
    /// <exception cref="System.InvalidOperationException">At least one session could not be restored; it stays stored for a retry.</exception>
    public void Restore()
    {
        int sessionCount = _sessions.Count;
        if (sessionCount > 0)
            logger.LogInformation(
                "Restoring visualization pipeline {VisualizationName} for diagnostic {DiagnosticCode}. " +
                "Sessions: {SessionCount}",
                pipelineName, diagnosticCode, sessionCount);

        Stopwatch stopwatch = Stopwatch.StartNew();
        Document? sessionDocument = _sessionDocument;

        // A closed document invalidates the stored Document wrapper, and starting a transaction from it
        // would throw before the sessions are classified. The sessions restore nothing without their
        // document, so they are restored individually instead.
        bool ownsTransaction = sessionDocument is { IsValidObject: true, IsModifiable: false };
        using Transaction? transaction = ownsTransaction
            ? new Transaction(
                sessionDocument!,
                ElementVisualizationLocalizations.GetString("restoreVisualization_transactionGroup", pipelineName))
            : null;
        if (transaction is not null && transaction.Start() != TransactionStatus.Started)
            throw new InvalidOperationException("Failed to start the visualization restore transaction.");

        // One commit for the whole restore makes Revit regenerate the view once. A sub-transaction per
        // session keeps a single failed session rollback-able, and the rest are still committed.
        bool useSubTransactions = transaction is not null
            || sessionDocument is { IsValidObject: true, IsModifiable: true };
        List<IRestoreSession> restoredSessions = [];
        List<Exception> errors = [];
        try
        {
            for (int index = _sessions.Count - 1; index >= 0; index--)
            {
                IRestoreSession session = _sessions[index];
                Exception? failure = RestoreSession(
                    index + 1, session, useSubTransactions ? sessionDocument : null);
                if (failure is not null)
                {
                    errors.Add(failure);
                    continue;
                }

                restoredSessions.Add(session);
            }

            if (transaction is not null && transaction.Commit() != TransactionStatus.Committed)
                throw new InvalidOperationException("Failed to commit the visualization restore transaction.");
        }
        catch
        {
            if (transaction is { } started && started.GetStatus() == TransactionStatus.Started)
                started.RollBack();
            throw;
        }

        foreach (IRestoreSession session in restoredSessions)
        {
            _sessions.Remove(session);
            try
            {
                session.Dispose();
            }
            catch (Exception exception)
            {
                // A session classified as restored above keeps its delegate, so disposing it repeats
                // the same failure. Disposal is best-effort, as in the pipeline's Dispose(bool).
                logger.LogDebug(
                    exception,
                    "Failed to dispose a visualization session of pipeline {VisualizationName} for " +
                    "diagnostic {DiagnosticCode}", pipelineName, diagnosticCode);
            }
        }

        if (errors.Count > 0)
        {
            AggregateException error = new(errors);
            // The first failure of a streak is unexpected; repeats of the same stuck sessions would
            // only spam the log (a poisoned API context or a permanently unrestorable session fails
            // every trigger identically), so they are warnings. A success or a new apply starts
            // a new streak. The exception stays attached either way.
            _consecutiveRestoreFailures++;
            if (_consecutiveRestoreFailures == 1)
                logger.LogError(
                    error,
                    "Failed to restore {FailedSessionCount} visualization sessions in pipeline " +
                    "{VisualizationName} for diagnostic {DiagnosticCode}; sessions retained for retry",
                    errors.Count, pipelineName, diagnosticCode);
            else
                logger.LogWarning(
                    error,
                    "Still failing to restore {FailedSessionCount} visualization sessions in pipeline " +
                    "{VisualizationName} for diagnostic {DiagnosticCode}; sessions retained for retry",
                    errors.Count, pipelineName, diagnosticCode);
            throw new InvalidOperationException("Failed to restore the previous visualization state.", error);
        }

        _consecutiveRestoreFailures = 0;
        _sessionDocument = null;

        if (sessionCount > 0)
            logger.LogInformation(
                "Visualization pipeline {VisualizationName} for diagnostic {DiagnosticCode} restored in " +
                "{ElapsedMilliseconds:F0} ms",
                pipelineName, diagnosticCode, stopwatch.Elapsed.TotalMilliseconds);
    }

    // Restores one session inside its own sub-transaction when a transaction is open, so one failed
    // session does not roll back the others. Returns the failure kept for a retry, or null when the
    // session counts as restored.
    private Exception? RestoreSession(
        int sessionNumber,
        IRestoreSession session,
        Document? parentTransactionDocument)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();
        Exception? failure;
        if (parentTransactionDocument is null)
        {
            failure = RestoreSessionCore(sessionNumber, session);
        }
        else
        {
            using SubTransaction subTransaction = new(parentTransactionDocument);
            subTransaction.Start();
            failure = RestoreSessionCore(sessionNumber, session);
            if (failure is null)
            {
                if (subTransaction.Commit() != TransactionStatus.Committed)
                    throw new InvalidOperationException(
                        $"Failed to commit the restore of visualization session {sessionNumber}.");
            }
            else
            {
                subTransaction.RollBack();
            }
        }

        if (failure is null)
            logger.LogInformation(
                "Visualization session {SessionNumber} of pipeline {VisualizationName} for " +
                "diagnostic {DiagnosticCode} restored in {ElapsedMilliseconds:F0} ms",
                sessionNumber, pipelineName, diagnosticCode, stopwatch.Elapsed.TotalMilliseconds);

        return failure;
    }

    // Restores the session and classifies its failure. Deleted objects and a view Revit refuses to
    // change count as restored: both would fail identically on every retry and block every later
    // request.
    private Exception? RestoreSessionCore(int sessionNumber, IRestoreSession session)
    {
        try
        {
            session.Restore();
            return null;
        }
        catch (Autodesk.Revit.Exceptions.InvalidObjectException exception)
        {
            // The Revit objects this session compensates no longer exist: they were deleted, or their
            // creation was undone (for example the user undid the visualization view creation). The
            // state to restore went with them.
            logger.LogWarning(
                exception,
                "Visualization session {SessionNumber} of pipeline {VisualizationName} for " +
                "diagnostic {DiagnosticCode} refers to deleted objects; treating it as restored",
                sessionNumber, pipelineName, diagnosticCode);
            return null;
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException exception)
        {
            // Revit refuses the restore when the view state no longer allows it, for example when a
            // view template started to control the detail level while the visualization was shown.
            // The requested visualization wins and the view keeps whatever the session could not
            // return.
            logger.LogWarning(
                exception,
                "Visualization session {SessionNumber} of pipeline {VisualizationName} for " +
                "diagnostic {DiagnosticCode} cannot be restored in the current view state; " +
                "treating it as restored",
                sessionNumber, pipelineName, diagnosticCode);
            return null;
        }
        catch (Exception exception)
        {
            return new InvalidOperationException(
                $"Failed to restore visualization session {sessionNumber}.", exception);
        }
    }
}
