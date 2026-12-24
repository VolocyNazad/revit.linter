using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerTimeScheduleTableTests
{
    [Fact]
    public void Interval_trigger_becomes_due_after_its_interval_and_advances_to_the_next_one()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "30m" }, now)!;
        CompiledTriggerSource source = new("time", schedule, false);
        ScheduledTrigger trigger = CreateTrigger("first", TriggerWhenMode.Any, source);
        TriggerTimeScheduleTable table = new();

        table.Reset([trigger], now, includeMissed: false);

        Assert.Equal(now.AddMinutes(30), table.NextDue);
        Assert.Empty(table.GetDueTriggers(now));
        Assert.Equal(["first"], table.GetDueTriggers(now.AddMinutes(30)));

        table.Advance("first", now.AddMinutes(30));
        Assert.Equal(now.AddMinutes(60), table.NextDue);
        Assert.Empty(table.GetDueTriggers(now.AddMinutes(30)));
    }

    [Fact]
    public void Time_of_day_trigger_with_run_missed_runs_now_only_on_the_first_schedule()
    {
        DateTime localNow = new(2026, 1, 5, 12, 0, 0, DateTimeKind.Unspecified);
        DateTimeOffset now = new(localNow, TimeZoneInfo.Local.GetUtcOffset(localNow));
        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", TimeOfDay = "09:00" }, now)!;
        CompiledTriggerSource source = new("time", schedule, RunMissed: true);
        ScheduledTrigger trigger = CreateTrigger("daily", TriggerWhenMode.Any, source);
        TriggerTimeScheduleTable table = new();

        table.Reset([trigger], now, includeMissed: false);
        Assert.Empty(table.GetDueTriggers(now));

        table.Reset([trigger], now, includeMissed: true);
        Assert.Equal(now, table.NextDue);
        Assert.Equal(["daily"], table.GetDueTriggers(now));

        // Re-enabling triggers or reloading the configuration later checks the next future occurrence only.
        table.Advance("daily", now);
        table.Reset([trigger], now, includeMissed: false);
        Assert.Empty(table.GetDueTriggers(now));
        Assert.True(table.NextDue > now);
    }

    [Fact]
    public void Missed_until_limits_catch_up_to_the_deadline_of_the_missed_occurrence()
    {
        static DateTimeOffset Local(int day, int hours, int minutes)
        {
            DateTime local = new(2026, 1, day, hours, minutes, 0, DateTimeKind.Unspecified);
            return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
        }

        DateTimeOffset now = Local(5, 19, 0);
        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = true,
                MissedUntil = "20:00",
            },
            now)!;
        CompiledTriggerSource source = new("time", schedule, RunMissed: true);
        ScheduledTrigger trigger = CreateTrigger("daily", TriggerWhenMode.Any, source);
        TriggerTimeScheduleTable table = new();

        table.Reset([trigger], now, includeMissed: true);
        Assert.Equal(now, table.NextDue);
        Assert.Equal(["daily"], table.GetDueTriggers(now));
        Assert.Equal(Local(5, 20, 0), table.GetCatchUpDeadline("daily", now));
        table.Advance("daily", now);
        Assert.Null(table.GetCatchUpDeadline("daily", now));

        table.Reset([trigger], Local(5, 20, 0), includeMissed: true);
        Assert.Empty(table.GetDueTriggers(Local(5, 20, 0)));
        Assert.Equal(Local(6, 18, 0), table.NextDue);

        // Yesterday's deadline no longer allows a catch-up in the morning of the next day.
        table.Reset([trigger], Local(6, 10, 0), includeMissed: true);
        Assert.Empty(table.GetDueTriggers(Local(6, 10, 0)));
        Assert.Equal(Local(6, 18, 0), table.NextDue);
    }

    [Fact]
    public void Missed_until_includes_the_scheduled_moment_and_excludes_its_deadline()
    {
        static DateTimeOffset Local(int day, int hours, int minutes, int seconds = 0)
        {
            DateTime local = new(2026, 1, day, hours, minutes, seconds, DateTimeKind.Unspecified);
            return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
        }

        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = true,
                MissedUntil = "20:00",
            },
            Local(5, 18, 0))!;
        ScheduledTrigger trigger = CreateTrigger(
            "daily",
            TriggerWhenMode.Any,
            new CompiledTriggerSource("time", schedule, RunMissed: true));
        TriggerTimeScheduleTable table = new();

        table.Reset([trigger], Local(5, 18, 0), includeMissed: true);
        Assert.Equal(["daily"], table.GetDueTriggers(Local(5, 18, 0)));

        table.Reset([trigger], Local(5, 19, 59, 59), includeMissed: true);
        Assert.Equal(["daily"], table.GetDueTriggers(Local(5, 19, 59, 59)));
        Assert.Equal(Local(5, 20, 0), table.GetCatchUpDeadline("daily", Local(5, 19, 59, 59)));

        table.Reset([trigger], Local(5, 20, 0), includeMissed: true);
        Assert.Empty(table.GetDueTriggers(Local(5, 20, 0)));
        Assert.Equal(Local(6, 18, 0), table.NextDue);
        Assert.Null(table.GetCatchUpDeadline("daily", Local(5, 20, 0)));
    }

    [Fact]
    public void Missed_until_end_of_day_does_not_catch_up_after_midnight()
    {
        static DateTimeOffset Local(int day, int hours, int minutes)
        {
            DateTime local = new(2026, 1, day, hours, minutes, 0, DateTimeKind.Unspecified);
            return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
        }

        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "23:30",
                RunMissed = true,
                MissedUntil = "24:00",
            },
            Local(5, 23, 30))!;
        ScheduledTrigger trigger = CreateTrigger(
            "late",
            TriggerWhenMode.Any,
            new CompiledTriggerSource("time", schedule, RunMissed: true));
        TriggerTimeScheduleTable table = new();

        table.Reset([trigger], Local(5, 23, 59), includeMissed: true);
        Assert.Equal(["late"], table.GetDueTriggers(Local(5, 23, 59)));
        Assert.Equal(Local(6, 0, 0), table.GetCatchUpDeadline("late", Local(5, 23, 59)));

        table.Reset([trigger], Local(6, 0, 0), includeMissed: true);
        Assert.Empty(table.GetDueTriggers(Local(6, 0, 0)));
        Assert.Equal(Local(6, 23, 30), table.NextDue);
    }

    [Fact]
    public void Missed_until_respects_the_configured_days()
    {
        static DateTimeOffset Local(int day, int hours, int minutes)
        {
            DateTime local = new(2026, 1, day, hours, minutes, 0, DateTimeKind.Unspecified);
            return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
        }

        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                Days = ["Mon"],
                RunMissed = true,
                MissedUntil = "20:00",
            },
            Local(5, 18, 0))!;
        ScheduledTrigger trigger = CreateTrigger(
            "monday",
            TriggerWhenMode.Any,
            new CompiledTriggerSource("time", schedule, RunMissed: true));
        TriggerTimeScheduleTable table = new();

        // Monday 2026-01-05, Tuesday 2026-01-06: Monday's deadline has already passed.
        table.Reset([trigger], Local(6, 19, 0), includeMissed: true);
        Assert.Empty(table.GetDueTriggers(Local(6, 19, 0)));
        Assert.Equal(Local(12, 18, 0), table.NextDue);
    }

    [Fact]
    public void Missed_until_uses_the_earliest_deadline_of_due_sources()
    {
        static DateTimeOffset Local(int day, int hours, int minutes)
        {
            DateTime local = new(2026, 1, day, hours, minutes, 0, DateTimeKind.Unspecified);
            return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
        }

        DateTimeOffset now = Local(5, 19, 0);
        TimeTriggerSchedule first = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = true,
                MissedUntil = "20:00",
            },
            now)!;
        TimeTriggerSchedule second = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = true,
                MissedUntil = "21:00",
            },
            now)!;
        ScheduledTrigger trigger = CreateTrigger(
            "either",
            TriggerWhenMode.Any,
            new CompiledTriggerSource("time", first, RunMissed: true),
            new CompiledTriggerSource("time", second, RunMissed: true));
        TriggerTimeScheduleTable table = new();

        table.Reset([trigger], now, includeMissed: true);
        Assert.Equal(Local(5, 20, 0), table.GetCatchUpDeadline("either", now));
    }

    [Fact]
    public void Missed_until_does_not_catch_up_before_the_scheduled_time_or_on_reload()
    {
        static DateTimeOffset Local(int day, int hours, int minutes)
        {
            DateTime local = new(2026, 1, day, hours, minutes, 0, DateTimeKind.Unspecified);
            return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
        }

        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration
            {
                Type = "time",
                TimeOfDay = "18:00",
                RunMissed = true,
                MissedUntil = "20:00",
            },
            Local(5, 17, 0))!;
        ScheduledTrigger trigger = CreateTrigger(
            "daily",
            TriggerWhenMode.Any,
            new CompiledTriggerSource("time", schedule, RunMissed: true));
        TriggerTimeScheduleTable table = new();

        table.Reset([trigger], Local(5, 17, 0), includeMissed: true);
        Assert.Empty(table.GetDueTriggers(Local(5, 17, 0)));
        Assert.Equal(Local(5, 18, 0), table.NextDue);

        // Only the startup schedule catches up; a configuration reload inside the window waits for tomorrow.
        table.Reset([trigger], Local(5, 19, 0), includeMissed: false);
        Assert.Empty(table.GetDueTriggers(Local(5, 19, 0)));
        Assert.Equal(Local(6, 18, 0), table.NextDue);
        Assert.Null(table.GetCatchUpDeadline("daily", Local(5, 19, 0)));
    }

    [Fact]
    public void Disabling_clears_the_schedule_and_reenabling_starts_from_the_new_moment()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "30m" }, now)!;
        ScheduledTrigger trigger = CreateTrigger(
            "first", TriggerWhenMode.Any, new CompiledTriggerSource("time", schedule, false));
        TriggerTimeScheduleTable table = new();
        table.Reset([trigger], now, includeMissed: true);

        table.Clear();

        Assert.Null(table.NextDue);
        Assert.Empty(table.GetDueTriggers(now.AddDays(1)));

        table.Reset([trigger], now.AddHours(2), includeMissed: false);

        Assert.Equal(now.AddHours(2).AddMinutes(30), table.NextDue);
        Assert.Empty(table.GetDueTriggers(now.AddHours(2)));
    }

    [Fact]
    public void Reloading_replaces_old_triggers_and_does_not_keep_their_schedule()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "30m" }, now)!;
        CompiledTriggerSource timeSource = new("time", schedule, false);
        TriggerTimeScheduleTable table = new();

        table.Reset(
            [CreateTrigger("removed", TriggerWhenMode.Any, timeSource)],
            now,
            includeMissed: false);
        table.Reset(
            [CreateTrigger("kept", TriggerWhenMode.Any, timeSource)],
            now,
            includeMissed: false);

        Assert.Equal(["kept"], table.GetDueTriggers(now.AddMinutes(30)));
    }

    [Fact]
    public void Interval_with_run_missed_and_time_of_day_without_run_missed_do_not_fire_immediately()
    {
        DateTime localNow = new(2026, 1, 5, 12, 0, 0, DateTimeKind.Unspecified);
        DateTimeOffset now = new(localNow, TimeZoneInfo.Local.GetUtcOffset(localNow));
        TimeTriggerSchedule interval = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "30m" }, now)!;
        TimeTriggerSchedule timeOfDay = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", TimeOfDay = "09:00" }, now)!;
        TriggerTimeScheduleTable table = new();

        table.Reset(
            [
                CreateTrigger(
                    "interval", TriggerWhenMode.Any, new CompiledTriggerSource("time", interval, RunMissed: true)),
                CreateTrigger(
                    "daily", TriggerWhenMode.Any, new CompiledTriggerSource("time", timeOfDay, RunMissed: false)),
            ],
            now,
            includeMissed: true);

        Assert.Empty(table.GetDueTriggers(now));
        Assert.Equal(now.AddMinutes(30), table.NextDue);
    }

    [Fact]
    public void Multiple_time_sources_in_all_mode_fire_when_both_are_due()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        TimeTriggerSchedule first = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "30m" }, now)!;
        TimeTriggerSchedule second = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "60m" }, now)!;
        TriggerTimeScheduleTable table = new();
        table.Reset(
            [
                CreateTrigger(
                    "both",
                    TriggerWhenMode.All,
                    new CompiledTriggerSource("time", first, false),
                    new CompiledTriggerSource("time", second, false)),
            ],
            now,
            includeMissed: false);

        Assert.Empty(table.GetDueTriggers(now.AddMinutes(30)));
        Assert.Equal(now.AddMinutes(60), table.NextDue);

        Assert.Equal(["both"], table.GetDueTriggers(now.AddMinutes(60)));
        table.Advance("both", now.AddMinutes(60));
        Assert.Equal(now.AddMinutes(120), table.NextDue);
        Assert.Empty(table.GetDueTriggers(now.AddMinutes(90)));
    }

    [Fact]
    public void All_mode_with_an_event_source_is_not_due_on_a_time_tick()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        TimeTriggerSchedule schedule = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "30m" }, now)!;
        CompiledTriggerSource timeSource = new("time", schedule, false);
        CompiledTriggerSource savedSource = new("documentSaved", null, false);
        TriggerTimeScheduleTable table = new();
        table.Reset(
            [CreateTrigger("both", TriggerWhenMode.All, timeSource, savedSource)],
            now,
            includeMissed: false);

        Assert.Empty(table.GetDueTriggers(now.AddMinutes(30)));
        Assert.Empty(table.GetDueTriggers(now.AddMinutes(60)));
        Assert.Null(table.NextDue);
    }

    [Fact]
    public void Nested_groups_skip_a_due_branch_whose_all_group_cannot_match()
    {
        DateTimeOffset now = new(2026, 1, 5, 10, 0, 0, TimeSpan.Zero);
        TimeTriggerSchedule first = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "30m" }, now)!;
        TimeTriggerSchedule second = TimeTriggerSchedule.TryCreate(
            new TriggerSourceConfiguration { Type = "time", Interval = "45m" }, now)!;
        CompiledTriggerSource firstSource = new("time", first, false);
        CompiledTriggerSource secondSource = new("time", second, false);
        CompiledTriggerSource savedSource = new("documentSaved", null, false);
        CompiledTriggerSource[] sources = [firstSource, secondSource, savedSource];
        CompiledTriggerCondition when = CompiledTriggerCondition.Group(
            TriggerWhenMode.Any,
            [
                CompiledTriggerCondition.Source(0),
                CompiledTriggerCondition.Group(
                    TriggerWhenMode.All,
                    [CompiledTriggerCondition.Source(1), CompiledTriggerCondition.Source(2)]),
            ]);
        TriggerTimeScheduleTable table = new();
        table.Reset([new ScheduledTrigger("nested", when, sources)], now, includeMissed: false);

        Assert.Equal(now.AddMinutes(30), table.NextDue);
        Assert.Equal(["nested"], table.GetDueTriggers(now.AddMinutes(30)));
        table.Advance("nested", now.AddMinutes(30));

        // At 10:45 the second time is due, but its branch still needs a save event.
        Assert.Equal(now.AddMinutes(60), table.NextDue);
        Assert.Empty(table.GetDueTriggers(now.AddMinutes(45)));

        DateTimeOffset at45 = now.AddMinutes(45);
        Assert.False(DiagnosticTriggerMatcher.TryMatchEvent(when, sources, "documentSaved"));
        Assert.Empty(table.GetDueTriggers(at45));
        Assert.Equal(now.AddMinutes(60), table.NextDue);
        Assert.Equal(["nested"], table.GetDueTriggers(now.AddMinutes(60)));
        table.Advance("nested", now.AddMinutes(60));
        Assert.Equal(now.AddMinutes(90), table.NextDue);
    }

    private static ScheduledTrigger CreateTrigger(
        string key, TriggerWhenMode mode, params CompiledTriggerSource[] sources) =>
        new(
            key,
            CompiledTriggerCondition.Group(
                mode,
                [.. sources.Select((_, index) => CompiledTriggerCondition.Source(index))]),
            sources);
}
