using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Parsing;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Reads, validates and resolves the trigger configuration file without Revit API types.</summary>
public static class TriggerConfigurationLoader
{
    /// <summary>Reads and resolves a trigger configuration file.</summary>
    /// <param name="path">The configuration file path.</param>
    /// <param name="includeInactive">Whether inactive triggers are included in the result.</param>
    /// <returns>The resolved triggers and the problems found.</returns>
    /// <remarks>A missing file is valid and yields no triggers. Invalid YAML, an invalid version or invalid
    /// defaults are errors and skip the whole file; an invalid trigger is a warning and skips only that trigger.</remarks>
    public static TriggerLoadResult LoadFile(string path, bool includeInactive = false)
    {
        if (!File.Exists(path)) return new TriggerLoadResult([], []);

        TriggerConfigurationFile? file;
        try
        {
            if (!TriggerConfigurationReader.TryReadFile(path, out file, out Exception? error))
            {
                string detail = error?.Message ?? string.Empty;
                return new TriggerLoadResult(
                    [],
                    [
                        new TriggerLoadProblem(
                            null,
                            $"Unable to read the file: {detail}",
                            true,
                            error,
                            TriggerProblemCode.InvalidYaml,
                            [detail]),
                    ]);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new TriggerLoadResult(
                [],
                [
                    new TriggerLoadProblem(
                        null,
                        exception.Message,
                        true,
                        exception,
                        TriggerProblemCode.FileUnreadable,
                        [exception.Message]),
                ]);
        }

        TriggerLoadResult load = Load(file, includeInactive);
        return new TriggerLoadResult(
            [.. load.Triggers.Select(trigger => trigger with { ConfigurationPath = path })],
            load.Problems);
    }

    /// <summary>Validates and resolves a parsed trigger configuration file.</summary>
    /// <param name="file">The parsed file, or <see langword="null"/> when the file is empty.</param>
    /// <param name="includeInactive">Whether inactive triggers are included in the result.</param>
    /// <returns>The resolved triggers and the problems found.</returns>
    public static TriggerLoadResult Load(TriggerConfigurationFile? file, bool includeInactive = false)
    {
        if (file is null)
        {
            return new TriggerLoadResult(
                [],
                [
                    new TriggerLoadProblem(
                        null,
                        "The file is empty; no triggers are active",
                        false,
                        Code: TriggerProblemCode.FileEmpty),
                ]);
        }

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);
        if (problems.Any(problem => problem.IsError))
            return new TriggerLoadResult([], problems);

        List<TriggerLoadProblem> resultProblems = [.. problems];

        List<ResolvedTrigger> triggers = [];
        List<TriggerConfiguration> configurations = file.Triggers ?? [];
        for (int index = 0; index < configurations.Count; index++)
        {
            TriggerConfiguration? trigger = configurations[index];
            if (trigger is null) continue;

            string name = trigger.Name is { } candidate && !string.IsNullOrWhiteSpace(candidate)
                ? candidate
                : $"(trigger {index + 1})";
            if (problems.Any(problem => string.Equals(problem.TriggerName, name, StringComparison.OrdinalIgnoreCase)))
                continue;

            List<TriggerLoadProblem> warnings = [];
            ResolvedTrigger? resolved = TriggerConfigurationResolver.Resolve(
                file.Defaults, trigger, index + 1, warnings, includeInactive);
            resultProblems.AddRange(warnings);
            if (resolved is not null) triggers.Add(resolved);
        }

        return new TriggerLoadResult(triggers, resultProblems);
    }
}
