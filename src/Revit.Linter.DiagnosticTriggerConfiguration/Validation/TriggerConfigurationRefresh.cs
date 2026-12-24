using Revit.Linter.DiagnosticTriggerConfiguration.Models;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Describes the outcome of reloading the trigger configuration file.</summary>
/// <param name="HasFileError">Whether the reload failed with a file-level error and the previous valid triggers remain active.</param>
/// <param name="Triggers">The resolved active triggers to use.</param>
/// <param name="Problems">The problems found during the reload.</param>
/// <param name="ProblemsChanged">Whether the formatted problems message changed.</param>
/// <param name="ConfiguredTriggers">The resolved triggers including inactive entries.</param>
public sealed record TriggerConfigurationRefresh(
    bool HasFileError,
    IReadOnlyList<ResolvedTrigger> Triggers,
    IReadOnlyList<TriggerLoadProblem> Problems,
    bool ProblemsChanged,
    IReadOnlyList<ResolvedTrigger> ConfiguredTriggers);
