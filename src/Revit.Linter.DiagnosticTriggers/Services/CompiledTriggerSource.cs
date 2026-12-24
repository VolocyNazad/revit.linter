namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Describes one compiled source of a trigger.</summary>
/// <param name="Type">The source type.</param>
/// <param name="Schedule">The schedule of a time source, or <see langword="null"/> for an event source.</param>
/// <param name="RunMissed">Whether a time source runs once on startup for a missed occurrence.</param>
internal sealed record CompiledTriggerSource(
    string Type,
    TimeTriggerSchedule? Schedule,
    bool RunMissed);
