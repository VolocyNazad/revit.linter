using Revit.Linter.Testing;

using Revit.Linter.ConfigurationPath;
using Revit.Linter.DiagnosticConfiguration.Models;
using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.UserDiagnostics.Tests;

public sealed class UserDiagnosticFixRegistrationTests : IDisposable
{
    private readonly TempDirectory _tempDirectory = new(nameof(UserDiagnosticFixRegistrationTests));

    public void Dispose() => _tempDirectory.Dispose();

    [Fact]
    public void Configured_yaml_fix_is_deserialized_from_the_shared_file()
    {
        Directory.CreateDirectory(_tempDirectory.Path);
        string path = Path.Combine(_tempDirectory.Path, ConfigurationPathUtils.DiagnosticsConfigFileName);
        File.WriteAllText(path, """
            version: 2
            rules:
              - type: custom
                code: TEST
                takeDocument: "true"
                take: "instance"
                check: "true"
                description: Test
                message: Test
                fixes:
                  - name: Delete target
                    steps:
                      - type: Delete
                        elementSets: [Target, Dependencies]
            """);

        DiagnosticConfigurationFile file = Assert.IsType<DiagnosticConfigurationFile>(
            ConfigurationPathUtils.GetDiagnosticConfiguration(path));
        DiagnosticRule rule = Assert.Single(file.Rules);
        ElementFixPipelineDefinition fix = Assert.Single(rule.Fixes);

        Assert.Equal("Delete target", fix.Name);
        Assert.Equal("Delete", fix.Steps[0].Type);
        Assert.Equal(["Target", "Dependencies"], fix.Steps[0].ElementSets);
    }

    [Fact]
    public void Configured_yaml_parameter_fix_step_keeps_parameter_and_value()
    {
        Directory.CreateDirectory(_tempDirectory.Path);
        string path = Path.Combine(_tempDirectory.Path, ConfigurationPathUtils.DiagnosticsConfigFileName);
        File.WriteAllText(path, """
            version: 2
            rules:
              - type: custom
                code: TEST
                takeDocument: "true"
                take: "instance"
                check: "true"
                fixes:
                  - name: Mark checked
                    steps:
                      - type: SetParameter
                        parameter: ALL_MODEL_INSTANCE_COMMENTS
                        value: "'checked'"
            """);

        DiagnosticConfigurationFile file = Assert.IsType<DiagnosticConfigurationFile>(
            ConfigurationPathUtils.GetDiagnosticConfiguration(path));
        DiagnosticRule rule = Assert.Single(file.Rules);
        ElementFixPipelineDefinition fix = Assert.Single(rule.Fixes);
        ElementFixStepDefinition step = fix.Steps[0];

        Assert.Equal("SetParameter", step.Type);
        Assert.Equal("ALL_MODEL_INSTANCE_COMMENTS", step.Parameter);
        Assert.Equal("'checked'", step.Value);
    }

}
