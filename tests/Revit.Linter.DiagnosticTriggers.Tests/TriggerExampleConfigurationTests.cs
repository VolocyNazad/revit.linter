using Revit.Linter.DiagnosticTriggerConfiguration.Validation;
using Revit.Linter.Testing;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerExampleConfigurationTests
{
    [Theory]
    [InlineData("triggers.config.yaml")]
    [InlineData("ru/triggers.config.yaml")]
    public void Example_configurations_are_valid(string relativePath)
    {
        string path = Path.Combine(RepositoryRoot.Find(), "wiki", "examples", "configuration", relativePath);

        TriggerLoadResult result = TriggerConfigurationLoader.LoadFile(path);

        Assert.Empty(result.Problems);
        Assert.NotEmpty(result.Triggers);
    }
}
