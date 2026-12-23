namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Represents one local time-of-day interval with an inclusive start and an exclusive end.</summary>
/// <param name="From">The inclusive local start.</param>
/// <param name="To">The exclusive local end; the end of the day is one day.</param>
public sealed record TriggerTimeInterval(TimeSpan From, TimeSpan To);
