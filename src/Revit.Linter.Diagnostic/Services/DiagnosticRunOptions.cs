namespace Revit.Linter.Diagnostic.Services;

/// <summary>Controls what one diagnostic run measures, logs and batches.</summary>
/// <param name="LogDurations">Whether per-diagnostic durations are measured and logged.</param>
/// <param name="BatchReports">Whether a diagnostic's findings are sent to the report as one batch.</param>
/// <param name="RecordRunDurations">Whether the duration of each diagnostic is kept for the checks pane.</param>
/// <param name="SkipOnDemand">Whether diagnostics that run only on an explicit request are left out.</param>
/// <param name="IncludedCodes">The codes to run, or <see langword="null"/> to run every enabled diagnostic.</param>
/// <remarks>
/// A full run logs durations, batches findings because it can produce tens of thousands of rows, and
/// records the durations the checks pane shows. An incremental run happens after ordinary edits, so it
/// keeps logging, batching and recorded durations off, and skips every diagnostic whose
/// <see cref="Revit.Linter.Core.Abstractions.Models.DiagnosticIdentity.RunsOnDemand"/> flag is set:
/// such a check costs seconds or changes the document, and the report refreshes itself after every click.
/// </remarks>
internal sealed record DiagnosticRunOptions(
    bool LogDurations,
    bool BatchReports,
    bool RecordRunDurations,
    bool SkipOnDemand,
    IReadOnlyCollection<string>? IncludedCodes = null)
{
    /// <summary>Gets the options of a full document or view run.</summary>
    public static DiagnosticRunOptions Full { get; } =
        new(LogDurations: true, BatchReports: true, RecordRunDurations: true, SkipOnDemand: false);

    /// <summary>Gets the options of an incremental run after an element change.</summary>
    public static DiagnosticRunOptions Incremental { get; } =
        new(LogDurations: false, BatchReports: false, RecordRunDurations: false, SkipOnDemand: true);

    /// <summary>Gets the options of a run whose findings the caller keeps instead of the report panes.</summary>
    /// <remarks>
    /// A collector runs on a document the caller owns, such as a family file opened for a batch check:
    /// the run never records durations, because the checks pane shows the active document only, and never
    /// skips an on-demand check, because the user asked for a full check of every selected document.
    /// </remarks>
    public static DiagnosticRunOptions Collected { get; } =
        new(LogDurations: true, BatchReports: true, RecordRunDurations: false, SkipOnDemand: false);
}
