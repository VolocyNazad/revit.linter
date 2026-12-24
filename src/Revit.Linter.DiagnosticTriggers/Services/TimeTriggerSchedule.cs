using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Computes the occurrence times of one time trigger source in local time.</summary>
internal sealed class TimeTriggerSchedule(
    bool isInterval,
    DateTimeOffset anchor,
    TimeSpan interval,
    TimeSpan timeOfDay,
    IReadOnlyList<DayOfWeek> days,
    TimeSpan? missedUntil)
{
    /// <summary>Gets whether the schedule repeats after a fixed interval rather than at a time of day.</summary>
    public bool IsInterval => isInterval;

    /// <summary>Gets the local time until which a missed occurrence may catch up, or <see langword="null"/> for the whole day.</summary>
    public TimeSpan? MissedUntil { get; } = missedUntil;

    /// <summary>Creates a schedule from a validated time source.</summary>
    /// <param name="source">The configured source.</param>
    /// <param name="anchor">The moment an interval schedule counts from.</param>
    /// <returns>The schedule, or <see langword="null"/> when the source is not a valid time source.</returns>
    public static TimeTriggerSchedule? TryCreate(TriggerSourceConfiguration source, DateTimeOffset anchor)
    {
        bool hasInterval = !string.IsNullOrWhiteSpace(source.Interval);
        bool hasTimeOfDay = !string.IsNullOrWhiteSpace(source.TimeOfDay);
        if (hasInterval == hasTimeOfDay) return null;

        if (hasInterval)
        {
            if (!TriggerDuration.TryParse(source.Interval, out TimeSpan parsedInterval)) return null;
            if (source.MissedUntil is not null) return null;
            return new TimeTriggerSchedule(true, anchor, parsedInterval, default, [], null);
        }

        if (!TriggerTimeOfDay.TryParse(source.TimeOfDay, out TimeSpan parsedTimeOfDay)) return null;
        if (!TriggerDays.TryParse(source.Days, out IReadOnlyList<DayOfWeek> parsedDays)) return null;
        TimeSpan? missedUntil = null;
        if (source.MissedUntil is not null)
        {
            if (source.RunMissed != true
                || !TriggerTimeWindow.TryParseTime(source.MissedUntil, out TimeSpan parsedMissedUntil, allowEndOfDay: true)
                || parsedMissedUntil <= parsedTimeOfDay)
                return null;
            missedUntil = parsedMissedUntil;
        }
        return new TimeTriggerSchedule(false, anchor, default, parsedTimeOfDay, parsedDays, missedUntil);
    }

    /// <summary>Gets the missed occurrence to catch up at startup, when one is still allowed.</summary>
    /// <param name="now">The current local moment.</param>
    /// <param name="catchUpDeadline">The local moment after which the missed occurrence is not caught up, or <see langword="null"/> when there is no deadline.</param>
    /// <returns><see langword="true"/> when a missed occurrence should run now; otherwise, <see langword="false"/>.</returns>
    public bool TryGetMissedDue(DateTimeOffset now, out DateTimeOffset? catchUpDeadline)
    {
        catchUpDeadline = null;
        if (isInterval) return false;

        DateTimeOffset? previous = GetPreviousDue(now);
        if (previous is null) return false;
        if (MissedUntil is not { } deadlineLimit) return true;

        DateTime localDeadline = previous.Value.LocalDateTime.Date + deadlineLimit;
        TimeZoneInfo zone = TimeZoneInfo.Local;
        if (zone.IsInvalidTime(localDeadline)) return false;
        DateTimeOffset deadline = new(localDeadline, zone.GetUtcOffset(localDeadline));
        if (now >= deadline) return false;
        catchUpDeadline = deadline;
        return true;
    }

    /// <summary>Gets the next occurrence strictly after the specified moment.</summary>
    /// <param name="after">The moment after which to look.</param>
    public DateTimeOffset? GetNextDue(DateTimeOffset after)
    {
        if (isInterval)
        {
            if (after < anchor) return anchor;
            long elapsed = (after - anchor).Ticks;
            long intervalTicks = interval.Ticks;
            long periods = elapsed / intervalTicks + 1;
            return anchor.AddTicks(periods * intervalTicks);
        }

        DateTime localDate = TimeZoneInfo.ConvertTime(after, TimeZoneInfo.Local).Date;
        for (int offset = 0; offset <= 8; offset++)
        {
            DateTimeOffset? candidate = CreateLocalOccurrence(localDate.AddDays(offset));
            if (candidate is not null && candidate.Value > after) return candidate;
        }

        return null;
    }

    /// <summary>Gets the latest occurrence at or before the specified moment.</summary>
    /// <param name="before">The moment at or before which to look.</param>
    public DateTimeOffset? GetPreviousDue(DateTimeOffset before)
    {
        if (isInterval)
        {
            if (before < anchor) return null;
            long elapsed = (before - anchor).Ticks;
            long intervalTicks = interval.Ticks;
            long periods = elapsed / intervalTicks;
            return anchor.AddTicks(periods * intervalTicks);
        }

        DateTime localDate = TimeZoneInfo.ConvertTime(before, TimeZoneInfo.Local).Date;
        for (int offset = 0; offset <= 8; offset++)
        {
            DateTimeOffset? candidate = CreateLocalOccurrence(localDate.AddDays(-offset));
            if (candidate is not null && candidate.Value <= before) return candidate;
        }

        return null;
    }

    private DateTimeOffset? CreateLocalOccurrence(DateTime date)
    {
        if (!days.Contains(date.DayOfWeek)) return null;

        DateTime local = date.Date + timeOfDay;
        TimeZoneInfo zone = TimeZoneInfo.Local;
        if (zone.IsInvalidTime(local)) return null;

        TimeSpan offset = zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset);
    }
}
