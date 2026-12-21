using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using System.Reflection;
using Revit.Linter.ConfigurationPath.Abstractions.Services;

namespace Revit.Linter.ElementVisualization.Abstractions.Services;

/// <summary>
/// Builds the element diagnostic registrations of a module from its implementation types.
/// </summary>
public sealed class ElementDiagnosticRegistrationComposer(
    IServiceProvider serviceProvider,
    IElementVisualizationPipelineFactory visualizationPipelineFactory,
    IBuiltInDiagnosticStateProvider builtInStateProvider)
{
    /// <summary>Creates the registrations of one module.</summary>
    /// <param name="identityCollectorType">A type in the module namespace that owns the diagnostics.</param>
    /// <param name="showAndSelectText">The localized name of the default show-and-select pipeline.</param>
    /// <param name="openViewText">The localized name of the open-view pipeline.</param>
    /// <returns>The registrations, in the order the module declares them.</returns>
    public IEnumerable<ElementDiagnosticRegistration> Compose(
        Type identityCollectorType, string showAndSelectText, string openViewText)
    {
        Assembly assembly = identityCollectorType.Assembly;
        string namespacePrefix = identityCollectorType.Namespace! + ".";

        IElementDiagnostic[] diagnostics = CreateImplementations<IElementDiagnostic>(assembly, namespacePrefix);
        IElementDiagnosticFilter[] filters = CreateImplementations<IElementDiagnosticFilter>(assembly, namespacePrefix);
        IElementDiagnosticDocumentFilter[] documentFilters =
            CreateImplementations<IElementDiagnosticDocumentFilter>(assembly, namespacePrefix);
        IElementFix[] fixes = CreateImplementations<IElementFix>(assembly, namespacePrefix);
        IElementVisualizationPipeline[] visualizationPipelines =
            CreateImplementations<IElementVisualizationPipeline>(assembly, namespacePrefix);

        foreach (IElementDiagnostic diagnostic in diagnostics)
        {
            ElementDiagnosticId identity = diagnostic.Identity;
            IElementVisualizationPipeline[] diagnosticVisualizationPipelines = visualizationPipelines
                .Where(pipeline => string.Equals(
                    pipeline.Identity.Code, identity.Code, StringComparison.Ordinal))
                .ToArray();
            if (diagnosticVisualizationPipelines.Length == 0)
                diagnosticVisualizationPipelines =
                    [visualizationPipelineFactory.Create(
                        identity,
                        showAndSelectText,
                        [new ElementVisualizationStepDefinition { Type = "Show" },
                            new ElementVisualizationStepDefinition
                            {
                                Type = "Select",
                                ElementSets = [ElementVisualizationSetKeys.Target]
                            }])];

            // Every built-in diagnostic carries the target-view pipeline, although only findings whose
            // target is a view offer it: the presenter decides per finding, so a check that starts
            // reporting views later needs no visualization of its own.
            IElementVisualizationPipeline openViewPipeline = new OpenViewVisualizationPipeline(
                identity,
                openViewText,
                serviceProvider.GetRequiredService<ILogger<OpenViewVisualizationPipeline>>());
            diagnosticVisualizationPipelines = [.. diagnosticVisualizationPipelines, openViewPipeline];

            yield return new ElementDiagnosticRegistration(
                identity,
                diagnostic,
                FindByCode(filters, identity.Code, item => item.Identity.Code),
                FindByCode(documentFilters, identity.Code, item => item.Identity.Code),
                builtInStateProvider.GetState(identity.Code, identity.DefaultSeverity, identity.IsActive),
                fixes.Where(fix => string.Equals(
                    fix.Identity.Code, identity.Code, StringComparison.Ordinal)).ToArray(),
                diagnosticVisualizationPipelines,
                builtInStateProvider.ConfigurationPath)
            {
                Documentation = new("Built-in element checks", "Встроенные проверки элементов"),
            };
        }
    }

    private T[] CreateImplementations<T>(Assembly assembly, string namespacePrefix) => assembly.GetTypes()
        .Where(type => type.IsClass && !type.IsAbstract && !type.IsNested &&
                       type.Namespace?.StartsWith(namespacePrefix, StringComparison.Ordinal) == true &&
                       typeof(T).IsAssignableFrom(type))
        .Select(type => (T)ActivatorUtilities.CreateInstance(serviceProvider, type))
        .ToArray();

    private static T FindByCode<T>(IEnumerable<T> items, string code, Func<T, string> getCode) =>
        items.Single(item => string.Equals(getCode(item), code, StringComparison.Ordinal));
}
