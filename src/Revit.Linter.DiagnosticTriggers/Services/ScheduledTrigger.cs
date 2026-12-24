namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Describes the fields of a trigger needed to evaluate its time schedules.</summary>
/// <param name="Key">The trigger key.</param>
/// <param name="When">The compiled condition tree of the trigger.</param>
/// <param name="Sources">The compiled trigger sources.</param>
internal sealed record ScheduledTrigger(
    string Key,
    CompiledTriggerCondition When,
    IReadOnlyList<CompiledTriggerSource> Sources);
