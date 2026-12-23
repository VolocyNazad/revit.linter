namespace Revit.Linter.DiagnosticTriggers.Abstractions.Services;

/// <summary>Provides the local time used by trigger schedules, prompts and runs.</summary>
public interface ITriggerClock
{
    /// <summary>Gets the current local moment.</summary>
    DateTimeOffset Now { get; }
}
