using Autodesk.Revit.DB;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Describes one active trigger with its resolved settings and compiled formula.</summary>
/// <param name="Key">A stable key of the trigger within the loaded configuration.</param>
/// <param name="Name">The trigger name.</param>
/// <param name="When">The compiled condition tree of the trigger.</param>
/// <param name="Sources">The sources of the trigger in traversal order.</param>
/// <param name="DocumentFilter">The compiled document filter, or <see langword="null"/> to accept every document.</param>
/// <param name="Checks">The check selector.</param>
/// <param name="AskBeforeRun">Whether the user is asked before the run.</param>
/// <param name="Snooze">How long a deferred or unanswered request waits before it is asked again.</param>
/// <param name="Report">The report destinations.</param>
/// <param name="Window">The local time-of-day window, or <see langword="null"/> for every time.</param>
internal sealed record CompiledTrigger(
    string Key,
    string Name,
    CompiledTriggerCondition When,
    IReadOnlyList<CompiledTriggerSource> Sources,
    Func<Document, bool>? DocumentFilter,
    DiagnosticCheckSelector Checks,
    bool AskBeforeRun,
    TimeSpan Snooze,
    IReadOnlyList<CompiledTriggerReportDestination> Report,
    TriggerTimeWindow? Window = null);
