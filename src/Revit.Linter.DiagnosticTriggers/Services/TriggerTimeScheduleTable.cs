namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Keeps the next due time of every time source of the active triggers.</summary>
internal sealed class TriggerTimeScheduleTable
{
    private readonly List<ScheduledTriggerState> _triggers = [];

    /// <summary>Rebuilds the schedule table from the active triggers.</summary>
    /// <param name="triggers">The active triggers.</param>
    /// <param name="now">The current local moment.</param>
    /// <param name="includeMissed">Whether a time-of-day source with <c>runMissed</c> runs now for a missed occurrence.</param>
    public void Reset(IEnumerable<ScheduledTrigger> triggers, DateTimeOffset now, bool includeMissed)
    {
        _triggers.Clear();
        foreach (ScheduledTrigger trigger in triggers)
        {
            List<SourceState> timeSources = [];
            for (int index = 0; index < trigger.Sources.Count; index++)
            {
                CompiledTriggerSource source = trigger.Sources[index];
                if (source.Schedule is not { } schedule) continue;

                DateTimeOffset? nextDue;
                DateTimeOffset? catchUpDeadline = null;
                if (includeMissed
                    && source.RunMissed
                    && !schedule.IsInterval
                    && schedule.TryGetMissedDue(now, out DateTimeOffset? deadline))
                {
                    nextDue = now;
                    catchUpDeadline = deadline;
                }
                else
                {
                    nextDue = schedule.GetNextDue(now);
                }

                timeSources.Add(new SourceState(index, schedule, nextDue, catchUpDeadline));
            }

            if (timeSources.Count > 0)
                _triggers.Add(new ScheduledTriggerState(
                    trigger.Key, trigger.When, trigger.Sources, timeSources));
        }
    }

    /// <summary>Drops every scheduled occurrence.</summary>
    public void Clear() => _triggers.Clear();

    /// <summary>Gets the keys of the triggers whose condition tree is satisfied by the due time sources.</summary>
    /// <param name="now">The current local moment.</param>
    public IReadOnlyList<string> GetDueTriggers(DateTimeOffset now)
    {
        List<string> result = [];
        foreach (ScheduledTriggerState trigger in _triggers)
        {
            HashSet<int> dueIndices = GetDueIndices(trigger, now);
            if (dueIndices.Count == 0) continue;
            if (DiagnosticTriggerMatcher.TryMatchTime(
                    trigger.When,
                    trigger.Sources,
                    dueIndices.Contains))
                result.Add(trigger.Key);
        }

        return result;
    }

    /// <summary>Moves every due time source of the trigger to its next occurrence.</summary>
    /// <param name="triggerKey">The trigger key.</param>
    /// <param name="now">The current local moment.</param>
    public void Advance(string triggerKey, DateTimeOffset now)
    {
        foreach (ScheduledTriggerState trigger in _triggers)
        {
            if (!string.Equals(trigger.Key, triggerKey, StringComparison.Ordinal)) continue;
            foreach (SourceState source in trigger.TimeSources)
            {
                if (source.NextDue is not { } due || due > now) continue;
                source.NextDue = source.Schedule.GetNextDue(now);
                source.CatchUpDeadline = null;
            }
        }
    }

    /// <summary>Gets the earliest catch-up deadline of the due time sources of the trigger.</summary>
    /// <param name="triggerKey">The trigger key.</param>
    /// <param name="now">The current local moment.</param>
    /// <returns>The deadline, or <see langword="null"/> when no due source has one.</returns>
    public DateTimeOffset? GetCatchUpDeadline(string triggerKey, DateTimeOffset now)
    {
        DateTimeOffset? deadline = null;
        foreach (ScheduledTriggerState trigger in _triggers)
        {
            if (!string.Equals(trigger.Key, triggerKey, StringComparison.Ordinal)) continue;
            foreach (SourceState source in trigger.TimeSources)
            {
                if (source.NextDue is not { } due || due > now || source.CatchUpDeadline is not { } sourceDeadline) continue;
                if (deadline is null || sourceDeadline < deadline) deadline = sourceDeadline;
            }
        }

        return deadline;
    }

    /// <summary>Gets the earliest next scheduled occurrence that can fire on a time tick.</summary>
    /// <remarks>
    /// A tick whose due sources do not satisfy the condition tree is skipped, so the timer does not
    /// spin on a time source that is only waiting for another source or for a condition that cannot
    /// fire on time.
    /// </remarks>
    public DateTimeOffset? NextDue
    {
        get
        {
            DateTimeOffset? next = null;
            foreach (ScheduledTriggerState trigger in _triggers)
            {
                DateTimeOffset? triggerDue = GetNextDue(trigger);
                if (triggerDue is { } due && (next is null || due < next)) next = due;
            }

            return next;
        }
    }

    private static DateTimeOffset? GetNextDue(ScheduledTriggerState trigger)
    {
        DateTimeOffset[] candidates =
        [
            .. trigger.TimeSources
                .Where(source => source.NextDue is not null)
                .Select(source => source.NextDue!.Value)
                .Distinct()
                .OrderBy(due => due),
        ];
        foreach (DateTimeOffset candidate in candidates)
        {
            HashSet<int> dueIndices = GetDueIndices(trigger, candidate);
            if (DiagnosticTriggerMatcher.TryMatchTime(
                    trigger.When,
                    trigger.Sources,
                    dueIndices.Contains))
                return candidate;
        }

        return null;
    }

    private static HashSet<int> GetDueIndices(ScheduledTriggerState trigger, DateTimeOffset moment) =>
        [
            .. trigger.TimeSources
                .Where(source => source.NextDue is { } due && due <= moment)
                .Select(source => source.Index),
        ];

    private sealed class ScheduledTriggerState(
        string key,
        CompiledTriggerCondition when,
        IReadOnlyList<CompiledTriggerSource> sources,
        IReadOnlyList<SourceState> timeSources)
    {
        public string Key { get; } = key;
        public CompiledTriggerCondition When { get; } = when;
        public IReadOnlyList<CompiledTriggerSource> Sources { get; } = sources;
        public IReadOnlyList<SourceState> TimeSources { get; } = timeSources;
    }

    private sealed class SourceState(
        int index,
        TimeTriggerSchedule schedule,
        DateTimeOffset? nextDue,
        DateTimeOffset? catchUpDeadline)
    {
        public int Index { get; } = index;
        public TimeTriggerSchedule Schedule { get; } = schedule;
        public DateTimeOffset? NextDue { get; set; } = nextDue;
        public DateTimeOffset? CatchUpDeadline { get; set; } = catchUpDeadline;
    }
}
