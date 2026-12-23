namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Describes one configured local time-of-day interval of a trigger window.</summary>
public sealed class TriggerWindowInterval
{
    /// <summary>Gets the inclusive local start time, for example <c>15:00</c>; omitted means <c>00:00</c>.</summary>
    public string? From { get; init; }

    /// <summary>Gets the exclusive local end time, for example <c>16:00</c>; omitted means <c>24:00</c>.</summary>
    public string? To { get; init; }
}
