using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.Testing;

/// <summary>Creates test visualization pipelines that record whether they were restored.</summary>
internal sealed class TestElementVisualizationPipelineFactory : IElementVisualizationPipelineFactory
{
    public IElementVisualizationPipeline Create(
        ElementDiagnosticId identity,
        string name,
        IReadOnlyList<ElementVisualizationStepDefinition> steps) =>
        new TestElementVisualizationPipeline(identity, name);
}

/// <summary>A visualization pipeline that only records its restore call.</summary>
internal sealed class TestElementVisualizationPipeline(ElementDiagnosticId identity, string value)
    : IElementVisualizationPipeline
{
    public ElementDiagnosticId Identity { get; } = identity;
    public string Value { get; } = value;
    public bool IsRestored { get; private set; }
    public bool Apply(ElementVisualizationContext context) => true;
    public void Restore() => IsRestored = true;
    public void Dispose() => Restore();
}
