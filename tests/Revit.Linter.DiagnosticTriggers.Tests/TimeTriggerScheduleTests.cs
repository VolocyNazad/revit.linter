using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TimeTriggerScheduleTests
{
    [Fact]
    public void Interval_schedule_computes_next_and_previous_occurrences()
    {
        DateTimeOffset anchor = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "30m" }, anchor)!;

        Assert.Equal(anchor.AddMinutes(30), schedule.GetNextDue(anchor));
        Assert.Equal(anchor.AddMinutes(60), schedule.GetNextDue(anchor.AddMinutes(30)));
        Assert.Equal(anchor.AddMinutes(30), schedule.GetPreviousDue(anchor.AddMinutes(45)));
        Assert.Null(schedule.GetPreviousDue(anchor.AddMinutes(-1)));
    }

    [Fact]
    public void Time_of_day_schedule_uses_local_time_and_respects_days()
    {
        TimeZoneInfo zone = TimeZoneInfo.Local;
        DateTime localDate = new(2026, 1, 5, 10, 0, 0, DateTimeKind.Unspecified); // Monday
        DateTimeOffset after = new(localDate, zone.GetUtcOffset(localDate));

        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                Days = ["Mon"],
            },
            after)!;

        DateTimeOffset? next = schedule.GetNextDue(after);
        Assert.NotNull(next);
        Assert.Equal(DayOfWeek.Monday, next.Value.DayOfWeek);
        Assert.Equal(18, next.Value.Hour);
        Assert.Equal(0, next.Value.Minute);

        DateTimeOffset? previous = schedule.GetPreviousDue(next.Value.AddMinutes(1));
        Assert.NotNull(previous);
        Assert.Equal(next, previous);
    }

    [Fact]
    public void Time_of_day_schedule_rejects_a_source_with_both_or_no_occurrence()
    {
        DateTimeOffset anchor = DateTimeOffset.Now;
        Assert.Null(TimeTriggerSchedule.TryCreate(new TriggerSourceConfiguration { Type = "time" }, anchor));
        Assert.Null(TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "10m", TimeOfDay = "10:00" }, anchor));
    }

    [Fact]
    public void Time_of_day_schedule_rejects_an_invalid_missed_until()
    {
        DateTimeOffset anchor = DateTimeOffset.Now;
        Assert.Null(TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = true,
                MissedUntil = "17:00",
            },
            anchor));
        Assert.Null(TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = false,
                MissedUntil = "20:00",
            },
            anchor));
        Assert.Null(TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                Interval = "30m",
                MissedUntil = "20:00",
            },
            anchor));
        Assert.Null(TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                Interval = "30m",
                MissedUntil = "",
            },
            anchor));
        Assert.Null(TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = true,
                MissedUntil = "24:01",
            },
            anchor));
        Assert.Null(TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = true,
                MissedUntil = "18:00",
            },
            anchor));
    }

    [Fact]
    public void Time_of_day_schedule_accepts_missed_until_at_the_end_of_the_day()
    {
        DateTimeOffset anchor = DateTimeOffset.Now;
        TimeTriggerSchedule? schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "23:59",
                RunMissed = true,
                MissedUntil = "24:00",
            },
            anchor);

        Assert.NotNull(schedule);
        Assert.Equal(TimeSpan.FromDays(1), schedule.MissedUntil);
    }
}
