using Revit.Linter.DiagnosticTriggerConfiguration.Models;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Validates the schema of the trigger configuration file without Revit API types.</summary>
/// <remarks>
/// The validator checks the file version, the field formats and the known source types. Formula
/// compilation needs the Revit API and happens when the trigger configuration is loaded by the trigger
/// module; a trigger whose formula cannot be compiled is skipped there as well.
/// </remarks>
public static class TriggerConfigurationValidator
{
    private static readonly string[] KnownSourceTypes =
        [
            TriggerSourceTypes.Time,
            TriggerSourceTypes.DocumentSaved,
            TriggerSourceTypes.DocumentSynchronized,
            TriggerSourceTypes.DocumentClosing,
            TriggerSourceTypes.DocumentOpened,
        ];

    private static readonly string[] KnownReportModes = ["replace", "append"];

    private static readonly string[] KnownReportFormats = ["html", "csv", "json", "yaml"];

    private const int MaxWhenDepth = 8;

    private const int MaxWhenConditions = 64;

    /// <summary>Validates a parsed trigger configuration file.</summary>
    /// <param name="file">The parsed file.</param>
    /// <returns>The problems found; an empty list means the file is valid.</returns>
    public static IReadOnlyList<TriggerLoadProblem> Validate(TriggerConfigurationFile file)
    {
        List<TriggerLoadProblem> problems = [];
        if (file.Version != TriggerConfigurationFormat.SupportedVersion)
        {
            problems.Add(FileProblem(
                TriggerProblemCode.FileVersionUnsupported,
                $"triggers.config.yaml: unsupported format version {file.Version}; expected version {TriggerConfigurationFormat.SupportedVersion}",
                file.Version.ToString(System.Globalization.CultureInfo.InvariantCulture),
                TriggerConfigurationFormat.SupportedVersion.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return problems;
        }

        if (file.Defaults is not null)
            ValidateSettings(file.Defaults, "defaults", problems);

        if (file.Triggers is null) return problems;
        HashSet<string> triggerNames = new(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < file.Triggers.Count; index++)
        {
            TriggerConfiguration? trigger = file.Triggers[index];
            if (trigger is null)
            {
                problems.Add(Problem(
                    $"(trigger {index + 1})",
                    TriggerProblemCode.TriggerEntryEmpty,
                    "the trigger entry is empty"));
                continue;
            }

            string name = string.IsNullOrWhiteSpace(trigger.Name) ? $"(trigger {index + 1})" : trigger.Name!;
            if (string.IsNullOrWhiteSpace(trigger.Name))
                problems.Add(Problem(name, TriggerProblemCode.TriggerNameMissing, "the trigger has no name"));
            else if (!triggerNames.Add(trigger.Name!))
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.DuplicateTriggerName,
                    $"the trigger name '{trigger.Name}' is used more than once",
                    trigger.Name!));
            ValidateSettings(trigger, name, problems);
        }

        return problems;
    }

    private static void ValidateSettings(TriggerSettings settings, string name, List<TriggerLoadProblem> problems)
    {
        if (settings.When is not null)
            ValidateWhen(settings.When, name, problems);

        if (settings.Checks is { } checks)
        {
            if (checks.Count == 0)
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.ChecksEmpty,
                    "checks is empty; use all to run every enabled check"));
            if (checks.Any(string.IsNullOrWhiteSpace))
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.ChecksEmptyEntry,
                    "checks contains an empty entry"));
        }

        if (settings.Snooze is { } snooze && !TriggerDuration.TryParse(snooze, out _))
            problems.Add(Problem(
                name,
                TriggerProblemCode.InvalidSnooze,
                $"invalid snooze duration '{snooze}'",
                snooze));

        if (settings.Window is { } window)
        {
            if (window.Intervals.Count == 0)
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.WindowNoIntervals,
                    "window has no intervals"));
            foreach (TriggerWindowInterval interval in window.Intervals)
            {
                bool hasFrom = !string.IsNullOrWhiteSpace(interval.From);
                bool hasTo = !string.IsNullOrWhiteSpace(interval.To);
                if (!hasFrom && !hasTo)
                {
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.WindowIntervalMissingBound,
                        "window interval needs from or to"));
                    continue;
                }

                TimeSpan from = TimeSpan.Zero;
                bool fromOk = !hasFrom
                    || TriggerTimeWindow.TryParseTime(interval.From, out from, allowEndOfDay: false);
                if (!fromOk)
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.InvalidWindowFrom,
                        $"invalid window from time '{interval.From}'",
                        interval.From ?? string.Empty));
                TimeSpan to = TimeSpan.FromDays(1);
                bool toOk = !hasTo
                    || TriggerTimeWindow.TryParseTime(interval.To, out to, allowEndOfDay: true);
                if (!toOk)
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.InvalidWindowTo,
                        $"invalid window to time '{interval.To}'",
                        interval.To ?? string.Empty));
                else if (fromOk && to <= from)
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.WindowToNotLater,
                        "window to must be later than window from"));
            }
        }

        if (settings.ReportMode is { } reportMode
            && !KnownReportModes.Contains(reportMode, StringComparer.OrdinalIgnoreCase))
            problems.Add(Problem(
                name,
                TriggerProblemCode.UnknownReportMode,
                $"unknown reportMode '{reportMode}'; expected replace or append",
                reportMode));

        if (settings.Report is { } report)
        {
            foreach (TriggerReportDestination destination in report)
            {
                if (destination is null)
                {
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.ReportDestinationEmpty,
                        "the report destination entry is empty"));
                    continue;
                }

                bool isLocal = string.Equals(destination.Type, "local", StringComparison.OrdinalIgnoreCase);
                bool isHttp = string.Equals(destination.Type, "http", StringComparison.OrdinalIgnoreCase);
                if (!isLocal && !isHttp)
                {
                    string type = destination.Type ?? "(none)";
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.UnknownReportDestinationType,
                        $"unknown report destination type '{type}'; expected local or http",
                        type));
                }
                else if (isLocal)
                {
                    if (string.IsNullOrWhiteSpace(destination.Path))
                        problems.Add(Problem(
                            name,
                            TriggerProblemCode.ReportDestinationNoPath,
                            "the report destination has no path"));
                }
                else if (string.IsNullOrWhiteSpace(destination.Url))
                {
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.HttpReportDestinationNoUrl,
                        "the HTTP report destination has no url"));
                }
                else if (!Uri.TryCreate(destination.Url, UriKind.Absolute, out Uri? uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                {
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.InvalidHttpReportUrl,
                        $"invalid HTTP report destination url '{destination.Url}'; expected an absolute http or https address",
                        destination.Url ?? string.Empty));
                }

                if (destination.Format is { } format
                    && !string.IsNullOrWhiteSpace(format)
                    && !KnownReportFormats.Contains(format, StringComparer.OrdinalIgnoreCase))
                    problems.Add(Problem(
                        name,
                        TriggerProblemCode.UnknownReportFormat,
                        $"unknown report format '{format}'; expected html, csv, json or yaml",
                        format));
            }
        }
    }

    private static void ValidateWhen(
        TriggerWhen when, string name, List<TriggerLoadProblem> problems)
    {
        bool hasShorthand = when.Mode is not null || when.Sources is not null;
        bool hasGroup = when.Any is not null || when.All is not null;
        if (hasShorthand && hasGroup)
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.WhenMixedShorthandAndGroup,
                "when cannot mix mode/sources with any/all"));
            return;
        }

        int conditionCount = 0;
        if (hasShorthand)
        {
            if (when.Mode is { } mode
                && !string.Equals(mode, "any", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(mode, "all", StringComparison.OrdinalIgnoreCase))
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.UnknownWhenMode,
                    $"unknown when mode '{mode}'; expected any or all",
                    mode));

            if (when.Sources is { } sources)
            {
                foreach (TriggerCondition? source in sources)
                    ValidateCondition(source, name, problems, depth: 1, ref conditionCount);
            }
            else if (!string.IsNullOrWhiteSpace(when.Mode))
            {
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.WhenModeWithoutSources,
                    "when has a mode but no sources"));
            }
        }

        if (!hasGroup) return;
        if (when.Any is not null && when.All is not null)
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.WhenBothAnyAndAll,
                "when has both any and all"));
            return;
        }

        ValidateGroup(when.Any ?? when.All, name, problems, depth: 1, ref conditionCount);
    }

    private static void ValidateGroup(
        List<TriggerCondition>? children,
        string name,
        List<TriggerLoadProblem> problems,
        int depth,
        ref int conditionCount)
    {
        if (depth > MaxWhenDepth)
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.WhenNestedTooDeep,
                $"when is nested too deeply; maximum depth is {MaxWhenDepth}",
                MaxWhenDepth.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return;
        }

        if (children is null || children.Count == 0)
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.WhenGroupEmpty,
                "condition group is empty"));
            return;
        }

        foreach (TriggerCondition? child in children)
            ValidateCondition(child, name, problems, depth, ref conditionCount);
    }

    private static void ValidateCondition(
        TriggerCondition? condition,
        string name,
        List<TriggerLoadProblem> problems,
        int depth,
        ref int conditionCount)
    {
        if (condition is null)
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.WhenConditionEmpty,
                "the trigger condition entry is empty"));
            return;
        }

        conditionCount++;
        if (conditionCount == MaxWhenConditions + 1)
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.WhenTooManyConditions,
                $"when has too many conditions; maximum is {MaxWhenConditions}",
                MaxWhenConditions.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return;
        }

        if (conditionCount > MaxWhenConditions) return;

        bool hasAny = condition.Any is not null;
        bool hasAll = condition.All is not null;
        bool hasSourceFields = condition.Type is not null
            || condition.Interval is not null
            || condition.TimeOfDay is not null
            || condition.Days is not null
            || condition.RunMissed is not null
            || condition.MissedUntil is not null;
        if (hasAny || hasAll)
        {
            if (hasAny && hasAll)
            {
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.WhenConditionBothAnyAndAll,
                    "condition has both any and all"));
                return;
            }

            if (hasSourceFields)
            {
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.WhenConditionMixedFields,
                    "condition mixes source fields with any or all"));
                return;
            }

            ValidateGroup(condition.Any ?? condition.All, name, problems, depth + 1, ref conditionCount);
            return;
        }

        ValidateSource(condition, name, problems);
    }

    private static void ValidateSource(
        TriggerSourceConfiguration source, string name, List<TriggerLoadProblem> problems)
    {
        if (string.IsNullOrWhiteSpace(source.Type))
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.SourceTypeMissing,
                "the trigger source has no type"));
            return;
        }

        if (!KnownSourceTypes.Contains(source.Type, StringComparer.Ordinal))
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.UnknownSourceType,
                $"unknown trigger source type '{source.Type}'",
                source.Type ?? string.Empty));
            return;
        }

        if (!string.Equals(source.Type, TriggerSourceTypes.Time, StringComparison.Ordinal))
        {
            if (source.MissedUntil is not null)
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.MissedUntilRequiresRunMissed,
                    "missedUntil requires timeOfDay with runMissed: true"));
            return;
        }

        bool hasInterval = !string.IsNullOrWhiteSpace(source.Interval);
        bool hasTimeOfDay = !string.IsNullOrWhiteSpace(source.TimeOfDay);
        if (hasInterval == hasTimeOfDay)
        {
            problems.Add(Problem(
                name,
                TriggerProblemCode.TimeSourceNeedsIntervalOrTimeOfDay,
                "a time source needs exactly one of interval or timeOfDay"));
            return;
        }

        if (hasInterval && !TriggerDuration.TryParse(source.Interval, out _))
            problems.Add(Problem(
                name,
                TriggerProblemCode.InvalidTimeInterval,
                $"invalid time interval '{source.Interval}'",
                source.Interval ?? string.Empty));
        TimeSpan parsedTimeOfDay = default;
        bool timeOfDayValid = hasTimeOfDay
            && TriggerTimeOfDay.TryParse(source.TimeOfDay, out parsedTimeOfDay);
        if (hasTimeOfDay && !timeOfDayValid)
            problems.Add(Problem(
                name,
                TriggerProblemCode.InvalidTimeOfDay,
                $"invalid timeOfDay '{source.TimeOfDay}'",
                source.TimeOfDay ?? string.Empty));
        if (source.MissedUntil is not null)
        {
            if (!hasTimeOfDay || source.RunMissed != true)
            {
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.MissedUntilRequiresRunMissed,
                    "missedUntil requires timeOfDay with runMissed: true"));
            }
            else if (!TriggerTimeWindow.TryParseTime(source.MissedUntil, out TimeSpan missedUntil, allowEndOfDay: true))
            {
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.InvalidMissedUntil,
                    $"invalid missedUntil '{source.MissedUntil}'",
                    source.MissedUntil ?? string.Empty));
            }
            else if (timeOfDayValid && missedUntil <= parsedTimeOfDay)
            {
                problems.Add(Problem(
                    name,
                    TriggerProblemCode.MissedUntilNotLater,
                    $"missedUntil '{source.MissedUntil}' must be later than timeOfDay '{source.TimeOfDay}'",
                    source.TimeOfDay ?? string.Empty,
                    source.MissedUntil ?? string.Empty));
            }
        }
        if (source.Days is not null && !TriggerDays.TryParse(source.Days, out _))
            problems.Add(Problem(
                name,
                TriggerProblemCode.UnknownDayName,
                "days contains an unknown day name"));
    }

    private static TriggerLoadProblem Problem(
        string? triggerName,
        TriggerProblemCode code,
        string message,
        params string[] arguments) =>
        triggerName is null or "defaults"
            ? TriggerLoadProblem.Error(triggerName, message, code, arguments: arguments)
            : TriggerLoadProblem.Warning(triggerName, message, code, arguments);

    private static TriggerLoadProblem FileProblem(
        TriggerProblemCode code,
        string message,
        params string[] arguments) =>
        TriggerLoadProblem.Error(null, message, code, arguments: arguments);
}
