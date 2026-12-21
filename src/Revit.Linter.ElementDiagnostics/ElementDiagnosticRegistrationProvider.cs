using Revit.Linter.ElementVisualization.Abstractions.Services;
using Revit.Linter.ConfigurationPath.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics;

internal sealed class ElementDiagnosticRegistrationProvider(
    IServiceProvider serviceProvider,
    IElementVisualizationPipelineFactory visualizationPipelineFactory,
    IBuiltInDiagnosticStateProvider builtInStateProvider)
    : IDiagnosticRegistrationProvider
{
    private readonly ElementDiagnosticRegistrationComposer _composer =
        new(serviceProvider, visualizationPipelineFactory, builtInStateProvider);

    public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics() =>
        _composer.Compose(
            typeof(ElementDiagnosticIdCollector),
            ElementDiagnosticLocalizations.GetString("show_and_select_visualization"),
            ElementDiagnosticLocalizations.GetString("open_view_visualization"));

    public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics() => [];
}
