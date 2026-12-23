namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>
/// Describes the settings shared by the trigger defaults and one configured trigger.
/// </summary>
/// <remarks>
/// Every property is optional so that one malformed trigger can be skipped without losing the rest of
/// the file. A trigger inherits a property from the defaults when its own value is absent.
/// </remarks>
public class TriggerSettings
{
    /// <summary>Gets whether the trigger is active; an absent value means active.</summary>
    public bool? IsActive { get; init; }

    /// <summary>Gets whether the trigger is hidden from the pane and never runs; an absent value means visible.</summary>
    public bool? IsHidden { get; init; }

    /// <summary>Gets the local time-of-day window in which the trigger may fire; an absent value accepts every time.</summary>
    public TriggerWindowSettings? Window { get; init; }

    /// <summary>Gets the sources and the combination mode of the trigger.</summary>
    public TriggerWhen? When { get; init; }

    /// <summary>Gets the checks the trigger runs: codes, masks, tags prefixed with <c>#</c>, or <c>all</c>.</summary>
    public List<string>? Checks { get; init; }

    /// <summary>Gets the document filter formula; an absent or empty value accepts every document.</summary>
    public string? Document { get; init; }

    /// <summary>Gets whether the user is asked before the triggered run.</summary>
    public bool? AskBeforeRun { get; init; }

    /// <summary>Gets the legacy <c>allowLater</c> flag accepted for backward compatibility and ignored.</summary>
    public bool? AllowLater { get; init; }

    /// <summary>Gets the legacy <c>allowSkip</c> flag accepted for backward compatibility and ignored.</summary>
    public bool? AllowSkip { get; init; }

    /// <summary>Gets how long a deferred or unanswered request waits before it is asked again.</summary>
    public string? Snooze { get; init; }

    /// <summary>Gets how the trigger report list relates to the defaults: <c>replace</c> or <c>append</c>.</summary>
    public string? ReportMode { get; init; }

    /// <summary>Gets the report destinations of the trigger.</summary>
    public List<TriggerReportDestination>? Report { get; init; }
}
