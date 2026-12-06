using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementFixing.DI;

namespace Revit.Linter.ElementFixing.RevitTests;

/// <summary>
/// Shared fixture for the element fix tests: a fresh project document per test, the fix pipeline
/// provider and the context helpers the tests call.
/// </summary>
public abstract class ElementFixTestBase : RevitApiTest
{
    private Document? _document;

    private protected Document CurrentDocument => _document!;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateDocument() => _document = Application.NewProjectDocument(UnitSystem.Metric);

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseDocument() => _document?.Close(false);

    private protected static ServiceProvider CreateProvider()
    {
        ServiceCollection services = new();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
            .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
            .AddSingleton<IFormulaCompilationNotifier, NullFormulaCompilationNotifier>()
            .AddElementFixing();
        return services.BuildServiceProvider();
    }

    private protected static IElementFix CreateFix(
        ServiceProvider provider,
        ElementFixStepDefinition[] steps) =>
        provider.GetRequiredService<IElementFixPipelineFactory>().Create(CreateIdentity(), "Test fix", steps);

    private protected static ElementFixStepDefinition SetParameter(string parameter, string value) =>
        new() { Type = "SetParameter", Parameter = parameter, Value = value };

    private protected static ElementFixStepDefinition DeleteStep(params string[] elementSets) =>
        new() { Type = "Delete", ElementSets = elementSets };

    private protected bool Execute(IElementFix fix, Element target, params Element[] dependencies)
    {
        using Transaction transaction = new(CurrentDocument, "Apply element fix");
        transaction.Start();
        bool result = ((IElementSetFix)fix).Execute(CreateContext(CurrentDocument, target, dependencies));
        transaction.Commit();
        return result;
    }

    private static ElementFixContext CreateContext(
        Document document,
        Element target,
        Element[] dependencies) => new(
        document,
        new Dictionary<string, IReadOnlyCollection<ElementId>>
        {
            [ElementVisualizationSetKeys.Target] = [target.Id],
            [ElementVisualizationSetKeys.Dependencies] = dependencies.Select(element => element.Id).ToArray(),
        });

    private static ElementDiagnosticId CreateIdentity() => new(
        "TEST", "Test", "Test", DiagnosticSeverity.Message, true, false, string.Empty);

    private sealed class NullFormulaCompilationNotifier : IFormulaCompilationNotifier
    {
        public void Notify()
        {
        }
    }
}
