using Revit.Linter.DiagnosticTriggerConfiguration.Editing;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Parsing;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerConfigurationTests
{
    [Theory]
    [InlineData("15m", 15)]
    [InlineData("2h", 120)]
    [InlineData("30s", 0.5)]
    [InlineData("1d", 1440)]
    public void Duration_parses_supported_units(string text, double expectedMinutes)
    {
        Assert.True(TriggerDuration.TryParse(text, out TimeSpan duration));
        Assert.Equal(expectedMinutes, duration.TotalMinutes, 3);
    }

    [Theory]
    [InlineData("0m")]
    [InlineData("15")]
    [InlineData("-5m")]
    [InlineData("abc")]
    [InlineData("")]
    public void Duration_rejects_invalid_text(string text)
    {
        Assert.False(TriggerDuration.TryParse(text, out _));
    }

    [Theory]
    [InlineData("00:00", 0, 0)]
    [InlineData("9:05", 9, 5)]
    [InlineData("18:00", 18, 0)]
    [InlineData("23:59", 23, 59)]
    public void Time_of_day_parses_hours_and_minutes(string text, int hours, int minutes)
    {
        Assert.True(TriggerTimeOfDay.TryParse(text, out TimeSpan timeOfDay));
        Assert.Equal(new TimeSpan(hours, minutes, 0), timeOfDay);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("12")]
    [InlineData("12:60")]
    [InlineData("24:00")]
    [InlineData("-1:00")]
    [InlineData("18:00:00")]
    public void Time_of_day_rejects_invalid_text(string text)
    {
        Assert.False(TriggerTimeOfDay.TryParse(text, out _));
    }

    [Fact]
    public void Days_default_to_every_day_and_accept_short_names()
    {
        Assert.True(TriggerDays.TryParse(null, out IReadOnlyList<DayOfWeek> all));
        Assert.Equal(7, all.Count);

        Assert.True(TriggerDays.TryParse([], out IReadOnlyList<DayOfWeek> empty));
        Assert.Equal(7, empty.Count);
        Assert.True(TriggerDays.TryParse(["Mon", "fri", "MONDAY"], out IReadOnlyList<DayOfWeek> selected));
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Friday], selected);

        Assert.False(TriggerDays.TryParse(["Mon", null!], out _));
        Assert.False(TriggerDays.TryParse([" "], out _));
        Assert.False(TriggerDays.TryParse(["Funday"], out _));
    }

    [Fact]
    public void Reader_parses_defaults_and_trigger_fields()
    {
        const string yaml = """
            version: 1
            defaults:
              checks: ["all"]
              askBeforeRun: false
              snooze: "15m"
              report:
                - type: local
                  format: html
                  path: "%DOCUMENTS%/reports/{doc}.html"
            triggers:
              - name: "After sync"
                isActive: true
                when:
                  mode: any
                  sources:
                    - type: documentSynchronized
                    - type: time
                      interval: "30m"
                checks: ["DOC*", "#Parameters"]
                askBeforeRun: true
                reportMode: append
                report:
                  - type: local
                    format: json
                    path: "%DOCUMENTS%/reports/{doc}.json"
            """;

        TriggerConfigurationFile? file = TriggerConfigurationReader.Read(yaml);

        Assert.NotNull(file);
        Assert.Equal(1, file.Version);
        Assert.Equal("all", Assert.Single(file.Defaults!.Checks!));
        TriggerConfiguration trigger = Assert.Single(file.Triggers!);
        Assert.Equal("After sync", trigger.Name);
        Assert.Equal("any", trigger.When!.Mode);
        Assert.Equal(2, trigger.When.Sources!.Count);
        Assert.Equal("30m", trigger.When.Sources[1].Interval);
        Assert.Equal(["DOC*", "#Parameters"], trigger.Checks);
        Assert.Equal("append", trigger.ReportMode);
        Assert.True(trigger.AskBeforeRun);
    }

    [Fact]
    public void Validator_accepts_a_complete_file()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            defaults:
              checks: ["all"]
              snooze: "15m"
              report:
                - type: local
                  format: html
                  path: "%DOCUMENTS%/reports/{doc}.html"
            triggers:
              - name: "Daily"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      days: ["Mon", "Fri"]
                      runMissed: true
              - name: "On save"
                when:
                  sources:
                    - type: documentSaved
            """)!;

        Assert.Empty(TriggerConfigurationValidator.Validate(file));
    }

    [Fact]
    public void Validator_reports_file_version_and_file_level_fields()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 2
            triggers: []
            """)!;

        TriggerLoadProblem problem = Assert.Single(TriggerConfigurationValidator.Validate(file));
        Assert.Null(problem.TriggerName);
        Assert.Contains("version", problem.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Reader_parses_nested_any_all_conditions()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Nested"
                when:
                  all:
                    - type: documentSynchronized
                    - any:
                        - type: documentSaved
                        - type: time
                          timeOfDay: "18:00"
                          days: ["Mon"]
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """)!;

        Assert.Empty(TriggerConfigurationValidator.Validate(file));
        TriggerConfiguration trigger = Assert.Single(file.Triggers!);
        Assert.Equal(2, trigger.When!.All!.Count);
        Assert.Equal("documentSynchronized", trigger.When.All[0].Type);
        Assert.Equal(2, trigger.When.All[1].Any!.Count);
        Assert.Equal("documentSaved", trigger.When.All[1].Any![0].Type);
        Assert.Equal("18:00", trigger.When.All[1].Any![1].TimeOfDay);
    }

    [Fact]
    public void Validator_reports_invalid_nested_groups()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Mixed"
                when:
                  mode: any
                  any:
                    - type: documentSaved
              - name: "Both"
                when:
                  any:
                    - type: documentSaved
                  all:
                    - type: documentSaved
              - name: "MixedCondition"
                when:
                  any:
                    - type: documentSaved
                      all:
                        - type: documentSaved
              - name: "EmptyGroup"
                when:
                  any: []
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);

        Assert.Contains(problems, problem => problem.TriggerName == "Mixed" && problem.Message.Contains("mix mode/sources"));
        Assert.Contains(problems, problem => problem.TriggerName == "Both" && problem.Message.Contains("both any and all"));
        Assert.Contains(problems, problem => problem.TriggerName == "MixedCondition" && problem.Message.Contains("mixes source fields"));
        Assert.Contains(problems, problem => problem.TriggerName == "EmptyGroup" && problem.Message.Contains("group is empty"));
    }

    [Fact]
    public void Validator_limits_when_depth_and_condition_count()
    {
        TriggerCondition deep = new() { Type = "documentSaved" };
        for (int depth = 0; depth < 9; depth++)
            deep = new TriggerCondition { Any = [deep] };
        TriggerConfigurationFile deepFile = new()
        {
            Version = 1,
            Triggers = [new TriggerConfiguration { Name = "Deep", When = new TriggerWhen { Any = [deep] } }],
        };

        Assert.Contains(
            TriggerConfigurationValidator.Validate(deepFile),
            problem => problem.TriggerName == "Deep" && problem.Message.Contains("too deeply"));

        TriggerCondition[] many = [.. Enumerable.Range(0, 65)
            .Select(_ => new TriggerCondition { Type = "documentSaved" })];
        TriggerConfigurationFile manyFile = new()
        {
            Version = 1,
            Triggers = [new TriggerConfiguration { Name = "Many", When = new TriggerWhen { Any = [.. many] } }],
        };

        Assert.Contains(
            TriggerConfigurationValidator.Validate(manyFile),
            problem => problem.TriggerName == "Many" && problem.Message.Contains("too many conditions"));
    }

    [Fact]
    public void Time_window_is_inclusive_at_start_exclusive_at_end_and_defaults_to_end_of_day()
    {
        TriggerTimeWindow? evening = TriggerTimeWindow.TryCreate(new TriggerWindowSettings
        {
            Intervals = [new TriggerWindowInterval { From = "18:00" }],
        });
        TriggerTimeWindow? afternoon = TriggerTimeWindow.TryCreate(new TriggerWindowSettings
        {
            Intervals = [new TriggerWindowInterval { From = "15:00", To = "16:00" }],
        });

        static DateTimeOffset Local(int day, int hours, int minutes) =>
            new(new DateTime(2026, 1, day, hours, minutes, 0, DateTimeKind.Local));

        Assert.NotNull(evening);
        Assert.False(evening.Contains(Local(5, 17, 59)));
        Assert.True(evening.Contains(Local(5, 18, 0)));
        Assert.True(evening.Contains(Local(5, 23, 59)));
        Assert.False(evening.Contains(Local(6, 0, 0)));
        Assert.NotNull(afternoon);
        Assert.True(afternoon.Contains(Local(5, 15, 0)));
        Assert.False(afternoon.Contains(Local(5, 16, 0)));

        TriggerTimeWindow? before = TriggerTimeWindow.TryCreate(new TriggerWindowSettings
        {
            Intervals = [new TriggerWindowInterval { To = "13:00" }],
        });
        Assert.NotNull(before);
        Assert.True(before.Contains(Local(5, 12, 59)));
        Assert.False(before.Contains(Local(5, 13, 0)));

        TriggerTimeWindow? multiple = TriggerTimeWindow.TryCreate(new TriggerWindowSettings
        {
            Intervals =
            [
                new TriggerWindowInterval { From = "09:00", To = "12:00" },
                new TriggerWindowInterval { From = "15:00", To = "18:00" },
            ],
        });
        Assert.NotNull(multiple);
        Assert.True(multiple.Contains(Local(5, 10, 0)));
        Assert.False(multiple.Contains(Local(5, 13, 0)));
        Assert.True(multiple.Contains(Local(5, 16, 0)));
    }

    [Fact]
    public void Validator_accepts_a_time_window_and_rejects_invalid_bounds()
    {
        TriggerConfigurationFile valid = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Evening"
                when:
                  sources:
                    - type: documentSynchronized
                window:
                  from: "18:00"
                  to: "24:00"
              - name: "Before lunch"
                when:
                  sources:
                    - type: documentSaved
                window:
                  to: "13:00"
              - name: "Two intervals"
                when:
                  sources:
                    - type: documentSaved
                window:
                  - from: "09:00"
                    to: "12:00"
                  - from: "15:00"
                    to: "18:00"
            """)!;
        Assert.Empty(TriggerConfigurationValidator.Validate(valid));

        TriggerConfigurationFile invalid = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Broken"
                when:
                  sources:
                    - type: documentSaved
                window:
                  from: "16:00"
                  to: "15:00"
            """)!;
        Assert.Contains(
            TriggerConfigurationValidator.Validate(invalid),
            problem => problem.TriggerName == "Broken" && problem.Message.Contains("later"));
    }

    [Fact]
    public void Validator_accepts_missed_until_only_for_a_time_of_day_with_run_missed()
    {
        TriggerConfigurationFile valid = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Evening"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      runMissed: true
                      missedUntil: "20:00"
              - name: "End of day"
                when:
                  sources:
                    - type: time
                      timeOfDay: "23:30"
                      runMissed: true
                      missedUntil: "24:00"
            """)!;

        Assert.Empty(TriggerConfigurationValidator.Validate(valid));
        Assert.Equal("20:00", valid.Triggers![0].When!.Sources![0].MissedUntil);
        Assert.Equal("24:00", valid.Triggers[1].When!.Sources![0].MissedUntil);

        TriggerConfigurationFile invalid = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "No runMissed"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      missedUntil: "20:00"
              - name: "Interval"
                when:
                  sources:
                    - type: time
                      interval: "30m"
                      runMissed: true
                      missedUntil: "20:00"
              - name: "Bad time"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      runMissed: true
                      missedUntil: "25:00"
              - name: "Not later"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      runMissed: true
                      missedUntil: "18:00"
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(invalid);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "No runMissed"
                && problem.Code == TriggerProblemCode.MissedUntilRequiresRunMissed);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Interval"
                && problem.Code == TriggerProblemCode.MissedUntilRequiresRunMissed);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Bad time"
                && problem.Code == TriggerProblemCode.InvalidMissedUntil);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Not later"
                && problem.Code == TriggerProblemCode.MissedUntilNotLater);
    }

    [Theory]
    [InlineData("00:00", "00:01")]
    [InlineData("00:00", "24:00")]
    [InlineData("18:00", "18:01")]
    [InlineData("18:00", "23:59")]
    [InlineData("18:00", "24:00")]
    [InlineData("23:59", "24:00")]
    public void Validator_accepts_missed_until_later_than_time_of_day(string timeOfDay, string missedUntil)
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read($"""
            version: 1
            triggers:
              - name: "Boundary"
                when:
                  sources:
                    - type: time
                      timeOfDay: "{timeOfDay}"
                      runMissed: true
                      missedUntil: "{missedUntil}"
            """)!;

        Assert.Empty(TriggerConfigurationValidator.Validate(file));
    }

    [Theory]
    [InlineData("18:00")]
    [InlineData("17:59")]
    public void Validator_rejects_missed_until_not_later_than_time_of_day(string missedUntil)
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read($"""
            version: 1
            triggers:
              - name: "Evening"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      runMissed: true
                      missedUntil: "{missedUntil}"
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Evening"
                && problem.Code == TriggerProblemCode.MissedUntilNotLater
                && problem.Arguments!.SequenceEqual(["18:00", missedUntil]));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("20:60")]
    [InlineData("24:01")]
    [InlineData("25:00")]
    [InlineData("-1:00")]
    [InlineData("8pm")]
    [InlineData("20:00:00")]
    public void Validator_rejects_invalid_missed_until_values(string missedUntil)
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read($"""
            version: 1
            triggers:
              - name: "Evening"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      runMissed: true
                      missedUntil: "{missedUntil}"
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Evening"
                && problem.Code == TriggerProblemCode.InvalidMissedUntil);
    }

    [Fact]
    public void Validator_rejects_missed_until_on_an_event_source()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "On save"
                when:
                  sources:
                    - type: documentSaved
                      missedUntil: "20:00"
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "On save"
                && problem.Code == TriggerProblemCode.MissedUntilRequiresRunMissed);
    }

    [Fact]
    public void Validator_does_not_compare_missed_until_with_an_invalid_time_of_day()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Bad time"
                when:
                  sources:
                    - type: time
                      timeOfDay: "24:00"
                      runMissed: true
                      missedUntil: "20:00"
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Bad time"
                && problem.Code == TriggerProblemCode.InvalidTimeOfDay);
        Assert.DoesNotContain(
            problems,
            problem => problem.TriggerName == "Bad time"
                && problem.Code == TriggerProblemCode.MissedUntilNotLater);
    }

    [Fact]
    public void Validator_rejects_missed_until_mixed_into_a_group_condition()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Mixed"
                when:
                  any:
                    - missedUntil: "20:00"
                      any:
                        - type: documentSaved
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Mixed"
                && problem.Code == TriggerProblemCode.WhenConditionMixedFields);
    }

    [Fact]
    public void Validator_reports_window_boundary_errors_and_an_empty_window()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "From midnight"
                when:
                  sources:
                    - type: documentSaved
                window:
                  from: "24:00"
              - name: "Past midnight"
                when:
                  sources:
                    - type: documentSaved
                window:
                  to: "24:01"
              - name: "Equal"
                when:
                  sources:
                    - type: documentSaved
                window:
                  from: "18:00"
                  to: "18:00"
              - name: "Empty"
                when:
                  sources:
                    - type: documentSaved
                window: []
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "From midnight" && problem.Code == TriggerProblemCode.InvalidWindowFrom);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Past midnight" && problem.Code == TriggerProblemCode.InvalidWindowTo);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Equal" && problem.Code == TriggerProblemCode.WindowToNotLater);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Empty" && problem.Code == TriggerProblemCode.WindowNoIntervals);
    }

    [Fact]
    public void Validator_reports_an_unknown_day_name_for_a_time_source()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Unknown day"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      days: ["Mon", "Funday"]
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);
        Assert.Contains(
            problems,
            problem => problem.TriggerName == "Unknown day"
                && problem.Code == TriggerProblemCode.UnknownDayName);
    }

    [Fact]
    public void Validator_accepts_http_report_destination_and_rejects_invalid_urls()
    {
        TriggerConfigurationFile valid = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Http"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: http
                    format: json
                    url: "https://reports.example.test/revit-linter"
            """)!;

        Assert.Empty(TriggerConfigurationValidator.Validate(valid));
        TriggerLoadResult loaded = TriggerConfigurationLoader.Load(valid);
        Assert.Empty(loaded.Problems);
        Assert.Equal("https://reports.example.test/revit-linter", Assert.Single(Assert.Single(loaded.Triggers).Report).Url);

        TriggerConfigurationFile invalid = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Missing"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: http
                    format: json
              - name: "Scheme"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: http
                    format: json
                    url: "ftp://reports.example.test/revit-linter"
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(invalid);
        Assert.Contains(problems, problem => problem.TriggerName == "Missing" && problem.Message.Contains("has no url"));
        Assert.Contains(problems, problem => problem.TriggerName == "Scheme" && problem.Message.Contains("invalid HTTP report destination url"));
    }

    [Fact]
    public void Validator_reports_invalid_trigger_fields()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            defaults:
              report:
                - type: local
                  path: "%DOCUMENTS%/{doc}.html"
            triggers:
              - name: "Broken"
                when:
                  mode: sometimes
                  sources:
                    - type: time
                    - type: documentSaved
                    - type: unknown
                checks: []
                snooze: "soon"
                reportMode: merge
                report:
                  - type: remote
                    format: pdf
                    path: "%DOCUMENTS%/{doc}.pdf"
              - name: ""
                when:
                  sources:
                    - type: documentOpened
            """)!;

        IReadOnlyList<TriggerLoadProblem> problems = TriggerConfigurationValidator.Validate(file);

        Assert.Contains(problems, problem => problem.TriggerName == "Broken" && problem.Message.Contains("mode"));
        Assert.Contains(problems, problem => problem.TriggerName == "Broken" && problem.Message.Contains("interval or timeOfDay"));
        Assert.Contains(problems, problem => problem.TriggerName == "Broken" && problem.Message.Contains("unknown trigger source"));
        Assert.Contains(problems, problem => problem.TriggerName == "Broken" && problem.Message.Contains("checks is empty"));
        Assert.Contains(problems, problem => problem.TriggerName == "Broken" && problem.Message.Contains("snooze"));
        Assert.Contains(problems, problem => problem.TriggerName == "Broken" && problem.Message.Contains("reportMode"));
        Assert.Contains(problems, problem => problem.TriggerName == "Broken" && problem.Message.Contains("unknown report destination"));
        Assert.Contains(problems, problem => problem.TriggerName == "Broken" && problem.Message.Contains("unknown report format"));
        Assert.Contains(problems, problem => problem.TriggerName == "(trigger 2)" && problem.Message.Contains("no name"));
    }

    [Fact]
    public void Editor_updates_existing_and_missing_isActive_preserving_comments()
    {
        const string yaml = """
            # keep this comment
            version: 1
            triggers:
              - name: "Existing"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
              - name: "Missing"
                when:
                  sources:
                    - type: documentSaved
            """;

        string updated = TriggerConfigurationEditor
            .Parse(yaml)
            .SetTriggerActive("Existing", true);
        updated = TriggerConfigurationEditor
            .Parse(updated)
            .SetTriggerActive("Missing", false);

        Assert.Contains("# keep this comment", updated, StringComparison.Ordinal);
        TriggerConfigurationFile file = TriggerConfigurationReader.Read(updated)!;
        Assert.True(file.Triggers![0].IsActive);
        Assert.False(file.Triggers[1].IsActive);
    }

    [Fact]
    public void Editor_removes_a_trigger_preserving_comments_and_other_triggers()
    {
        const string yaml = """
            # keep this comment
            version: 1
            triggers:
              - name: "First"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
              - name: "Second"
                when:
                  sources:
                    - type: documentSynchronized
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """;

        string updated = TriggerConfigurationEditor.Parse(yaml).RemoveTrigger("First");

        Assert.Contains("# keep this comment", updated, StringComparison.Ordinal);
        TriggerConfigurationFile file = TriggerConfigurationReader.Read(updated)!;
        TriggerConfiguration trigger = Assert.Single(file.Triggers!);
        Assert.Equal("Second", trigger.Name);
        Assert.Throws<InvalidOperationException>(() =>
            TriggerConfigurationEditor.Parse(updated).RemoveTrigger("Missing"));
    }

    [Fact]
    public void Editor_removes_the_last_trigger_without_touching_the_previous_lines()
    {
        const string yaml = """
            version: 1
            triggers:
              - name: "First"
                when:
                  sources:
                    - type: documentSaved
              - name: "Second"
                when:
                  sources:
                    - type: documentSynchronized
            """;

        string updated = TriggerConfigurationEditor.Parse(yaml).RemoveTrigger("Second");

        TriggerConfigurationFile file = TriggerConfigurationReader.Read(updated)!;
        Assert.Equal("First", Assert.Single(file.Triggers!).Name);
    }

    [Fact]
    public void Loader_can_include_inactive_triggers_for_the_list()
    {
        TriggerConfigurationFile file = TriggerConfigurationReader.Read("""
            version: 1
            triggers:
              - name: "Disabled"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
              - name: "Hidden"
                isHidden: true
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """)!;

        Assert.Empty(TriggerConfigurationLoader.Load(file).Triggers);
        ResolvedTrigger trigger = Assert.Single(TriggerConfigurationLoader.Load(file, includeInactive: true).Triggers);
        Assert.Equal("Disabled", trigger.Name);
        Assert.False(trigger.IsActive);
    }
}
