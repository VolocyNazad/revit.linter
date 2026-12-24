namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Describes one source of a trigger.</summary>
public class TriggerSourceConfiguration
{
    /// <summary>Gets the source type, for example <c>time</c>, <c>documentSaved</c> or <c>documentSynchronized</c>.</summary>
    public string? Type { get; init; }

    /// <summary>Gets the interval of a time trigger, for example <c>15m</c>.</summary>
    public string? Interval { get; init; }

    /// <summary>Gets the time of day of a time trigger, for example <c>18:00</c>.</summary>
    public string? TimeOfDay { get; init; }

    /// <summary>Gets the days of week of a time-of-day trigger, for example <c>Mon</c>.</summary>
    public List<string>? Days { get; init; }

    /// <summary>Gets whether a time trigger runs once on startup for a missed occurrence.</summary>
    public bool? RunMissed { get; init; }

    /// <summary>Gets the local time until which a missed time-of-day occurrence may catch up, for example <c>20:00</c>.</summary>
    /// <remarks>Valid only together with <see cref="TimeOfDay"/> and <see cref="RunMissed"/> set to <see langword="true"/>.</remarks>
    public string? MissedUntil { get; init; }
}
