namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Describes one trigger after its defaults and per-trigger values are merged.</summary>
/// <param name="Name">The trigger name.</param>
/// <param name="When">The normalized condition tree of the trigger.</param>
/// <param name="Checks">The effective check list.</param>
/// <param name="DocumentFormula">The document filter formula, or <see langword="null"/> to accept every document.</param>
/// <param name="AskBeforeRun">Whether the user is asked before the run.</param>
/// <param name="Snooze">How long a deferred or unanswered request waits before it is asked again.</param>
/// <param name="Report">The effective report destinations.</param>
/// <param name="IsActive">Whether the trigger is active.</param>
/// <param name="Window">The configured time-of-day window, or <see langword="null"/> for every time.</param>
/// <param name="ConfigurationPath">The path of the file that declares the trigger, or <see langword="null"/> when unresolved.</param>
public sealed record ResolvedTrigger(
    string Name,
    TriggerCondition When,
    IReadOnlyList<string> Checks,
    string? DocumentFormula,
    bool AskBeforeRun,
    TimeSpan Snooze,
    IReadOnlyList<TriggerReportDestination> Report,
    bool IsActive = true,
    TriggerWindowSettings? Window = null,
    string? ConfigurationPath = null);
