using Revit.Linter.DiagnosticTriggerConfiguration.Models;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Holds the active triggers and the problems of one loaded trigger configuration file.</summary>
/// <param name="Triggers">The resolved active triggers.</param>
/// <param name="Problems">The problems found while loading.</param>
public sealed record TriggerLoadResult(
    IReadOnlyList<ResolvedTrigger> Triggers,
    IReadOnlyList<TriggerLoadProblem> Problems);
