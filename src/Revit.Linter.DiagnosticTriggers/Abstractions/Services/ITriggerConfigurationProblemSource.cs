using Revit.Linter.DiagnosticTriggerConfiguration.Validation;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;

namespace Revit.Linter.DiagnosticTriggers.Abstractions.Services;

/// <summary>Publishes the problems found while loading the trigger configuration file.</summary>
/// <remarks>
/// The property exposes the latest state for initial reads and late subscribers; the event carries the
/// problems of the particular reload that changed the state.
/// </remarks>
public interface ITriggerConfigurationProblemSource
{
    /// <summary>Gets the current problems formatted as one message, or <see langword="null"/> when there are none.</summary>
    string? CurrentProblems { get; }

    /// <summary>Gets the structured problems of the current configuration, or an empty list when there are none.</summary>
    IReadOnlyList<TriggerLoadProblem> CurrentProblemDetails { get; }

    /// <summary>Occurs when <see cref="CurrentProblems"/> or <see cref="CurrentProblemDetails"/> changes.</summary>
    event EventHandler<TriggerConfigurationProblemsChangedEventArgs>? Changed;
}
