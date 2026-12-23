using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerConfigurationLoaderTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), nameof(TriggerConfigurationLoaderTests), Guid.NewGuid().ToString("N"));

    public TriggerConfigurationLoaderTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // Best effort cleanup of a test directory.
        }
    }

    [Fact]
    public void Missing_file_loads_no_triggers_without_problems()
    {
        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(Path.Combine(_directory, "missing.yaml"));

        Assert.Empty(result.Triggers);
        Assert.Empty(result.Problems);
    }

    [Fact]
    public void Empty_file_reports_a_warning_and_no_triggers()
    {
        string path = WriteFile(string.Empty);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        TriggerLoadProblem problem = Assert.Single(result.Problems);
        Assert.False(problem.IsError);
        Assert.Equal(TriggerProblemCode.FileEmpty, problem.Code);
    }

    [Fact]
    public void Invalid_yaml_reports_a_structured_problem()
    {
        string path = WriteFile("version: 1\ntriggers: [\n");

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        TriggerLoadProblem problem = Assert.Single(result.Problems);
        Assert.True(problem.IsError);
        Assert.Equal(TriggerProblemCode.InvalidYaml, problem.Code);
        Assert.NotNull(problem.Arguments);
        Assert.NotEmpty(problem.Arguments);
    }

    [Fact]
    public void Invalid_snooze_reports_a_structured_problem_with_arguments()
    {
        string path = WriteFile("""
            version: 1
            triggers:
              - name: "Invalid"
                snooze: "never"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        TriggerLoadProblem problem = Assert.Single(result.Problems);
        Assert.Equal(TriggerProblemCode.InvalidSnooze, problem.Code);
        Assert.Equal("Invalid", problem.TriggerName);
        Assert.Equal(["never"], problem.Arguments);
    }

    [Fact]
    public void Duplicate_trigger_names_are_reported_and_skipped()
    {
        string path = WriteFile("""
            version: 1
            triggers:
              - name: "Same"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
              - name: "same"
                when:
                  sources:
                    - type: documentSynchronized
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        TriggerLoadProblem problem = Assert.Single(result.Problems);
        Assert.Equal(TriggerProblemCode.DuplicateTriggerName, problem.Code);
        Assert.Equal("same", problem.TriggerName);
    }

    [Fact]
    public void Unknown_key_reports_an_error()
    {
        string path = WriteFile("""
            version: 1
            triggers:
              - name: "Unknown"
                askBeforRun: true
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        Assert.True(Assert.Single(result.Problems).IsError);
    }

    [Fact]
    public void Invalid_yaml_reports_an_error()
    {
        string path = WriteFile("version: 1\ntriggers: [\n");

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        Assert.True(Assert.Single(result.Problems).IsError);
    }

    [Fact]
    public void Newer_version_skips_the_whole_file()
    {
        string path = WriteFile("""
            version: 2
            triggers:
              - name: "Valid"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        TriggerLoadProblem problem = Assert.Single(result.Problems);
        Assert.True(problem.IsError);
        Assert.Null(problem.TriggerName);
    }

    [Fact]
    public void Invalid_defaults_skip_the_whole_file()
    {
        string path = WriteFile("""
            version: 1
            defaults:
              snooze: "never"
              report:
                - type: local
                  path: "%DOCUMENTS%/{doc}.html"
            triggers:
              - name: "Valid"
                when:
                  sources:
                    - type: documentSaved
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        Assert.Contains(result.Problems, problem => problem.IsError && problem.Message.Contains("snooze"));
    }

    [Fact]
    public void Invalid_trigger_is_skipped_and_valid_trigger_is_kept()
    {
        string path = WriteFile("""
            version: 1
            defaults:
              report:
                - type: local
                  format: html
                  path: "%DOCUMENTS%/{doc}.html"
            triggers:
              - name: "Invalid"
                when:
                  sources:
                    - type: time
              - name: "Valid"
                when:
                  sources:
                    - type: documentSaved
                reportMode: append
                report:
                  - type: local
                    format: json
                    path: "%DOCUMENTS%/{doc}.json"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        ResolvedTrigger trigger = Assert.Single(result.Triggers);
        Assert.Equal("Valid", trigger.Name);
        Assert.Equal(2, trigger.Report.Count);
        TriggerLoadProblem warning = Assert.Single(result.Problems);
        Assert.False(warning.IsError);
        Assert.Equal("Invalid", warning.TriggerName);
    }

    [Fact]
    public void Inactive_trigger_and_trigger_without_report_are_not_loaded()
    {
        string path = WriteFile("""
            version: 1
            triggers:
              - name: "Inactive"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
              - name: "No report"
                when:
                  sources:
                    - type: documentSaved
              - name: "Active"
                when:
                  sources:
                    - type: documentClosedOrOpened
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        Assert.Contains(result.Problems, problem => !problem.IsError && problem.Message.Contains("no report destinations")
            && problem.Code == TriggerProblemCode.SkippedNoReportDestinations);
        Assert.Contains(result.Problems, problem => !problem.IsError && problem.Message.Contains("unknown trigger source")
            && problem.Code == TriggerProblemCode.UnknownSourceType);
    }

    [Fact]
    public void Invalid_missed_until_skips_only_that_trigger()
    {
        string path = WriteFile("""
            version: 1
            triggers:
              - name: "Broken"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      runMissed: true
                      missedUntil: "17:00"
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
              - name: "Valid"
                when:
                  sources:
                    - type: time
                      timeOfDay: "18:00"
                      runMissed: true
                      missedUntil: "20:00"
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        ResolvedTrigger trigger = Assert.Single(result.Triggers);
        Assert.Equal("Valid", trigger.Name);
        Assert.Contains(
            result.Problems,
            problem => problem.TriggerName == "Broken"
                && problem.Code == TriggerProblemCode.MissedUntilNotLater);
    }

    [Fact]
    public void Invalid_missed_until_in_defaults_skips_the_whole_file()
    {
        string path = WriteFile("""
            version: 1
            defaults:
              when:
                sources:
                  - type: time
                    timeOfDay: "18:00"
                    runMissed: true
                    missedUntil: "18:00"
              report:
                - type: local
                  path: "%DOCUMENTS%/{doc}.html"
            triggers:
              - name: "Valid"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Triggers);
        Assert.Contains(
            result.Problems,
            problem => problem.IsError
                && problem.TriggerName == "defaults"
                && problem.Code == TriggerProblemCode.MissedUntilNotLater);
    }

    [Fact]
    public void Loaded_triggers_keep_the_path_of_the_file_that_declares_them()
    {
        string path = WriteFile("""
            version: 1
            triggers:
              - name: "Valid"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        ResolvedTrigger trigger = Assert.Single(result.Triggers);
        Assert.Equal(path, trigger.ConfigurationPath);
    }

    private string WriteFile(string content)
    {
        string path = Path.Combine(_directory, "triggers.config.yaml");
        File.WriteAllText(path, content);
        return path;
    }
}
