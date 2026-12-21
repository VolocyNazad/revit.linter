using Revit.Linter.ElementVisualization.Abstractions.Services;
using Revit.Linter.ConfigurationPath.Abstractions.Services;

namespace Revit.Linter.TypeCatalogDiagnostics;

internal sealed class TypeCatalogDiagnosticRegistrationProvider(
    IServiceProvider serviceProvider,
    IElementVisualizationPipelineFactory visualizationPipelineFactory,
    IBuiltInDiagnosticStateProvider builtInStateProvider)
    : IDiagnosticRegistrationProvider
{
    private readonly ElementDiagnosticRegistrationComposer _composer =
        new(serviceProvider, visualizationPipelineFactory, builtInStateProvider);

    public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics() =>
        _composer.Compose(
            typeof(TypeCatalogDiagnosticIdCollector),
            TypeCatalogDiagnosticLocalizations.GetString("show_and_select_visualization"),
            TypeCatalogDiagnosticLocalizations.GetString("open_view_visualization"));

    public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics() => [];
}
