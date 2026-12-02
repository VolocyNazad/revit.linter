namespace Revit.Linter.Diagnostic.Services;

/// <summary>Controls what one diagnostic run measures, logs and batches.</summary>
/// <param name="LogDurations">Whether per-diagnostic durations are measured and logged.</param>
/// <param name="BatchReports">Whether a diagnostic's findings are sent to the report as one batch.</param>
/// <param name="RecordRunDurations">Whether the duration of each diagnostic is kept for the checks pane.</param>
/// <param name="SkipOnDemand">Whether diagnostics that run only on an explicit request are left out.</param>
/// <remarks>
/// A full run logs durations, batches findings because it can produce tens of thousands of rows, and
/// records the durations the checks pane shows. An incremental run happens after ordinary edits, so it
/// keeps logging, batching and recorded durations off, and skips every diagnostic whose
/// <see cref="Revit.Linter.Core.Abstractions.Models.ElementDiagnosticId.RunsOnDemand"/> flag is set:
/// such a check costs seconds or changes the document, and the report refreshes itself after every click.
/// </remarks>
internal sealed record DiagnosticRunOptions(bool LogDurations, bool BatchReports, bool RecordRunDurations, bool SkipOnDemand)
{
    /// <summary>Gets the options of a full document or view run.</summary>
    public static DiagnosticRunOptions Full { get; } =
        new(LogDurations: true, BatchReports: true, RecordRunDurations: true, SkipOnDemand: false);

    /// <summary>Gets the options of an incremental run after an element change.</summary>
    public static DiagnosticRunOptions Incremental { get; } =
        new(LogDurations: false, BatchReports: false, RecordRunDurations: false, SkipOnDemand: true);
}
