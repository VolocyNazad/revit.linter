using Revit.Linter.DiagnosticTriggerConfiguration.Validation;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerConfigurationFileStateTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), nameof(TriggerConfigurationFileStateTests), Guid.NewGuid().ToString("N"));

    public TriggerConfigurationFileStateTests() => Directory.CreateDirectory(_directory);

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
    public void Broken_file_keeps_the_previous_valid_triggers_and_clears_the_error_after_fixing()
    {
        string path = Path.Combine(_directory, "triggers.config.yaml");
        File.WriteAllText(path, ValidConfig("Valid"));
        TriggerConfigurationFileState state = new(path);

        TriggerConfigurationRefresh initial = state.Reload();
        Assert.False(initial.HasFileError);
        Assert.Equal("Valid", Assert.Single(initial.Triggers).Name);
        Assert.Null(state.CurrentProblems);

        File.WriteAllText(path, "version: 1\ntriggers: [\n");
        TriggerConfigurationRefresh broken = state.Reload();
        Assert.True(broken.HasFileError);
        Assert.True(broken.ProblemsChanged);
        Assert.Equal("Valid", Assert.Single(broken.Triggers).Name);
        Assert.NotNull(state.CurrentProblems);

        File.WriteAllText(path, ValidConfig("Fixed"));
        TriggerConfigurationRefresh fixedAgain = state.Reload();
        Assert.False(fixedAgain.HasFileError);
        Assert.True(fixedAgain.ProblemsChanged);
        Assert.Equal("Fixed", Assert.Single(fixedAgain.Triggers).Name);
        Assert.Null(state.CurrentProblems);
    }

    [Fact]
    public void Refresh_exposes_active_and_inactive_triggers_and_keeps_both_after_a_file_error()
    {
        string path = Path.Combine(_directory, "triggers.config.yaml");
        File.WriteAllText(path, """
            version: 1
            triggers:
              - name: "Active"
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
              - name: "Inactive"
                isActive: false
                when:
                  sources:
                    - type: documentSaved
                report:
                  - type: local
                    path: "%DOCUMENTS%/{doc}.html"
            """);
        TriggerConfigurationFileState state = new(path);

        TriggerConfigurationRefresh initial = state.Reload();

        Assert.Equal(["Active"], initial.Triggers.Select(trigger => trigger.Name));
        Assert.Equal(["Active", "Inactive"], initial.ConfiguredTriggers.Select(trigger => trigger.Name));

        File.WriteAllText(path, "version: 1\ntriggers: [\n");
        TriggerConfigurationRefresh broken = state.Reload();

        Assert.True(broken.HasFileError);
        Assert.Equal(["Active"], broken.Triggers.Select(trigger => trigger.Name));
        Assert.Equal(["Active", "Inactive"], broken.ConfiguredTriggers.Select(trigger => trigger.Name));
        Assert.Contains(broken.Problems, problem => problem.Code == TriggerProblemCode.InvalidYaml);
    }

    [Fact]
    public void Reloading_the_same_error_reports_no_error_change()
    {
        string path = Path.Combine(_directory, "triggers.config.yaml");
        File.WriteAllText(path, "version: 1\ntriggers: [\n");
        TriggerConfigurationFileState state = new(path);

        TriggerConfigurationRefresh first = state.Reload();
        TriggerConfigurationRefresh second = state.Reload();

        Assert.True(first.ProblemsChanged);
        Assert.False(second.ProblemsChanged);
        Assert.NotNull(state.CurrentProblems);
    }

    [Fact]
    public void Deleting_the_file_clears_the_triggers_without_an_error()
    {
        string path = Path.Combine(_directory, "triggers.config.yaml");
        File.WriteAllText(path, ValidConfig("Valid"));
        TriggerConfigurationFileState state = new(path);
        state.Reload();

        File.Delete(path);
        TriggerConfigurationRefresh refresh = state.Reload();

        Assert.False(refresh.HasFileError);
        Assert.Empty(refresh.Triggers);
        Assert.Null(state.CurrentProblems);
    }

    private static string ValidConfig(string name) => $$"""
        version: 1
        triggers:
          - name: "{{name}}"
            when:
              sources:
                - type: documentSaved
            report:
              - type: local
                path: "%DOCUMENTS%/{doc}.html"
        """;
}
