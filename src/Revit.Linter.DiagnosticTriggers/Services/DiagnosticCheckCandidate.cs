namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Describes one registered check evaluated by a check selector.</summary>
/// <param name="Code">The stable check code.</param>
/// <param name="Tags">The tags of the check.</param>
/// <param name="IsEnabled">Whether the check currently participates in execution.</param>
/// <param name="IsPreview">Whether the check is still in preview.</param>
internal sealed record DiagnosticCheckCandidate(
    string Code,
    IReadOnlyList<string> Tags,
    bool IsEnabled,
    bool IsPreview);
