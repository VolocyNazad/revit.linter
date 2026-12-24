using Revit.Linter.DiagnosticTriggerConfiguration.Models;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Merges the shared defaults of the trigger configuration file with one trigger.</summary>
/// <remarks>
/// The resolver is Revit-independent so the merging rules stay covered by headless tests. Formula
/// compilation and time-schedule construction happen in the trigger runtime.
/// </remarks>
public static class TriggerConfigurationResolver
{
    private const string DefaultSnooze = "15m";

    /// <summary>Resolves one trigger against the file defaults.</summary>
    /// <param name="defaults">The shared defaults, or <see langword="null"/>.</param>
    /// <param name="trigger">The trigger to resolve.</param>
    /// <param name="index">The one-based trigger position used in fallback names.</param>
    /// <param name="warnings">Receives reasons the trigger is skipped, or <see langword="null"/> to discard them.</param>
    /// <param name="includeInactive">Whether an inactive trigger is returned instead of being skipped.</param>
    /// <returns>The resolved trigger, or <see langword="null"/> when it is inactive or invalid.</returns>
    public static ResolvedTrigger? Resolve(
        TriggerSettings? defaults,
        TriggerConfiguration trigger,
        int index,
        ICollection<TriggerLoadProblem>? warnings = null,
        bool includeInactive = false)
    {
        if (trigger.IsHidden ?? defaults?.IsHidden ?? false) return null;
        bool isActive = trigger.IsActive ?? defaults?.IsActive ?? true;
        if (!isActive && !includeInactive) return null;

        string name = string.IsNullOrWhiteSpace(trigger.Name) ? $"(trigger {index})" : trigger.Name!;
        TriggerWhen? when = trigger.When ?? defaults?.When;
        TriggerCondition? condition = ResolveWhen(when);
        if (condition is null || CountLeaves(condition) == 0)
        {
            warnings?.Add(Warning(
                name,
                TriggerProblemCode.SkippedNoSources,
                $"Trigger '{name}' was skipped: it has no sources"));
            return null;
        }

        WarnImpossibleAll(condition, name, warnings);

        List<string> checks = trigger.Checks ?? defaults?.Checks ?? ["all"];
        if (checks.Count == 0)
        {
            warnings?.Add(Warning(
                name,
                TriggerProblemCode.SkippedChecksEmpty,
                $"Trigger '{name}' was skipped: its checks list is empty"));
            return null;
        }

        string snoozeText = trigger.Snooze ?? defaults?.Snooze ?? DefaultSnooze;
        TimeSpan snooze = TriggerDuration.TryParse(snoozeText, out TimeSpan parsedSnooze)
            ? parsedSnooze
            : TimeSpan.FromMinutes(15);

        List<TriggerReportDestination> report = ResolveReport(defaults, trigger, out bool hasReport);
        if (!hasReport)
        {
            warnings?.Add(Warning(
                name,
                TriggerProblemCode.SkippedNoReportDestinations,
                $"Trigger '{name}' was skipped: it has no report destinations"));
            return null;
        }

        return new ResolvedTrigger(
            name,
            condition,
            checks,
            string.IsNullOrWhiteSpace(trigger.Document ?? defaults?.Document)
                ? null
                : trigger.Document ?? defaults?.Document,
            trigger.AskBeforeRun ?? defaults?.AskBeforeRun ?? false,
            snooze,
            report,
            isActive,
            trigger.Window ?? defaults?.Window);
    }

    /// <summary>Resolves every trigger of a parsed file in file order.</summary>
    /// <param name="file">The parsed trigger configuration file.</param>
    /// <param name="warnings">Receives reasons triggers are skipped, or <see langword="null"/> to discard them.</param>
    /// <returns>The resolved active triggers.</returns>
    public static IReadOnlyList<ResolvedTrigger> ResolveAll(
        TriggerConfigurationFile file, ICollection<TriggerLoadProblem>? warnings = null)
    {
        List<ResolvedTrigger> resolved = [];
        List<TriggerConfiguration> triggers = file.Triggers ?? [];
        for (int index = 0; index < triggers.Count; index++)
        {
            TriggerConfiguration? trigger = triggers[index];
            if (trigger is null) continue;
            ResolvedTrigger? item = Resolve(file.Defaults, trigger, index + 1, warnings);
            if (item is not null) resolved.Add(item);
        }

        return resolved;
    }

    private static TriggerLoadProblem Warning(
        string triggerName, TriggerProblemCode code, string message) =>
        TriggerLoadProblem.Warning(triggerName, message, code);

    private static TriggerCondition? ResolveWhen(TriggerWhen? when)
    {
        if (when is null) return null;
        bool hasGroup = when.Any is not null || when.All is not null;
        bool hasShorthand = when.Mode is not null || when.Sources is not null;
        if (hasGroup && hasShorthand) return null;
        if (hasGroup)
        {
            if (when.Any is not null && when.All is not null) return null;
            return new TriggerCondition { Any = when.Any, All = when.All };
        }

        if (when.Sources is null) return null;
        bool isAll = string.Equals(when.Mode, "all", StringComparison.OrdinalIgnoreCase);
        return isAll
            ? new TriggerCondition { All = when.Sources }
            : new TriggerCondition { Any = when.Sources };
    }

    private static int CountLeaves(TriggerCondition condition)
    {
        if (condition.Any is { } any)
            return any.Where(child => child is not null).Sum(CountLeaves);
        if (condition.All is { } all)
            return all.Where(child => child is not null).Sum(CountLeaves);
        return condition.Type is null ? 0 : 1;
    }

    private static void WarnImpossibleAll(
        TriggerCondition condition, string triggerName, ICollection<TriggerLoadProblem>? warnings)
    {
        if (condition.All is { } all)
        {
            TriggerCondition[] children = [.. all.Where(child => child is not null)];
            ConditionCapabilities capabilities = Describe(new TriggerCondition { All = [.. children] });
            if (capabilities.EventTypes.Count == 0 && !capabilities.CanFireOnTime)
            {
                warnings?.Add(Warning(
                    triggerName,
                    TriggerProblemCode.SkippedImpossibleAll,
                    $"Trigger '{triggerName}' cannot fire: an all group combines different event source types or a time source with an event source"));
            }

            foreach (TriggerCondition child in children)
                WarnImpossibleAll(child, triggerName, warnings);
        }
        else if (condition.Any is { } any)
        {
            foreach (TriggerCondition child in any.Where(child => child is not null))
                WarnImpossibleAll(child, triggerName, warnings);
        }
    }

    private static ConditionCapabilities Describe(TriggerCondition condition)
    {
        if (condition.Any is { } any)
        {
            HashSet<string> types = new(StringComparer.Ordinal);
            bool canFireOnTime = false;
            foreach (TriggerCondition child in any.Where(child => child is not null))
            {
                ConditionCapabilities capabilities = Describe(child);
                types.UnionWith(capabilities.EventTypes);
                canFireOnTime |= capabilities.CanFireOnTime;
            }

            return new ConditionCapabilities(types, canFireOnTime);
        }

        if (condition.All is { } all)
        {
            HashSet<string>? types = null;
            bool canFireOnTime = true;
            bool hasChild = false;
            foreach (TriggerCondition child in all.Where(child => child is not null))
            {
                hasChild = true;
                ConditionCapabilities capabilities = Describe(child);
                if (types is null)
                    types = new HashSet<string>(capabilities.EventTypes, StringComparer.Ordinal);
                else
                    types.IntersectWith(capabilities.EventTypes);
                canFireOnTime &= capabilities.CanFireOnTime;
            }

            return new ConditionCapabilities(
                types ?? new HashSet<string>(StringComparer.Ordinal),
                hasChild && canFireOnTime);
        }

        if (string.Equals(condition.Type, TriggerSourceTypes.Time, StringComparison.Ordinal))
            return new ConditionCapabilities(new HashSet<string>(StringComparer.Ordinal), true);
        if (string.IsNullOrWhiteSpace(condition.Type))
            return new ConditionCapabilities(new HashSet<string>(StringComparer.Ordinal), false);
        return new ConditionCapabilities(
            new HashSet<string>(StringComparer.Ordinal) { condition.Type! },
            false);
    }

    private static List<TriggerReportDestination> ResolveReport(
        TriggerSettings? defaults,
        TriggerConfiguration trigger,
        out bool hasReport)
    {
        List<TriggerReportDestination> defaultDestinations = defaults?.Report ?? [];
        List<TriggerReportDestination>? triggerDestinations = trigger.Report;
        string mode = trigger.ReportMode ?? defaults?.ReportMode ?? "replace";
        List<TriggerReportDestination> effective = [];
        if (triggerDestinations is null)
            effective.AddRange(defaultDestinations);
        else if (string.Equals(mode, "append", StringComparison.OrdinalIgnoreCase))
            effective.AddRange(defaultDestinations.Concat(triggerDestinations));
        else
            effective.AddRange(triggerDestinations);

        effective.RemoveAll(destination => destination is null
            || (string.Equals(destination.Type, "http", StringComparison.OrdinalIgnoreCase)
                ? string.IsNullOrWhiteSpace(destination.Url)
                : string.IsNullOrWhiteSpace(destination.Path)));
        hasReport = effective.Count > 0;
        return effective;
    }

    private sealed record ConditionCapabilities(HashSet<string> EventTypes, bool CanFireOnTime);
}
