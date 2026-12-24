using Revit.Linter.DiagnosticTriggerConfiguration.Validation;

namespace Revit.Linter.DiagnosticTriggers.Abstractions.Models;

/// <summary>Describes a change of the problems found in the trigger configuration file.</summary>
/// <param name="currentProblems">The problems published by this change, or <see langword="null"/> when there are none.</param>
/// <param name="problems">The structured problems published by this change.</param>
public sealed class TriggerConfigurationProblemsChangedEventArgs(
    string? currentProblems,
    IReadOnlyList<TriggerLoadProblem>? problems = null) : EventArgs
{
    /// <summary>Gets the problems published by this change, or <see langword="null"/> when there are none.</summary>
    public string? CurrentProblems { get; } = currentProblems;

    /// <summary>Gets the structured problems published by this change.</summary>
    public IReadOnlyList<TriggerLoadProblem> Problems { get; } = problems ?? [];
}
