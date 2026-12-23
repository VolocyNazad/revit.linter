using Revit.Linter.DiagnosticTriggerConfiguration.Models;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Keeps the last valid trigger configuration and the current problem message.</summary>
/// <remarks>
/// A file-level error keeps the previous valid trigger definitions active until the file is fixed,
/// while a valid file replaces them, including an empty or deleted file that intentionally disables
/// all triggers.
/// </remarks>
public sealed class TriggerConfigurationFileState(string path)
{
    private IReadOnlyList<ResolvedTrigger> _triggers = [];

    /// <summary>Gets the current problems message, or <see langword="null"/> when there are no problems.</summary>
    public string? CurrentProblems { get; private set; }

    /// <summary>Reloads the file and updates the current triggers and problem message.</summary>
    public TriggerConfigurationRefresh Reload()
    {
        TriggerLoadResult load = TriggerConfigurationLoader.LoadFile(path, includeInactive: true);
        bool hasFileError = load.Problems.Any(problem => problem.IsError);
        if (!hasFileError) _triggers = load.Triggers;

        string? problemsMessage = load.Problems.Count == 0
            ? null
            : string.Join(
                Environment.NewLine,
                load.Problems.Select(problem => problem.TriggerName is { } name
                    ? $"{name}: {problem.Message}"
                    : problem.Message));
        bool problemsChanged = !string.Equals(CurrentProblems, problemsMessage, StringComparison.Ordinal);
        CurrentProblems = problemsMessage;
        return new TriggerConfigurationRefresh(
            hasFileError,
            [.. _triggers.Where(trigger => trigger.IsActive)],
            load.Problems,
            problemsChanged,
            _triggers);
    }
}
