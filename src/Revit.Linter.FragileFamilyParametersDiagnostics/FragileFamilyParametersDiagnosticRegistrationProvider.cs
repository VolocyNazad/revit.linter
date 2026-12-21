using Revit.Linter.ElementVisualization.Abstractions.Services;
using Revit.Linter.ConfigurationPath.Abstractions.Services;

namespace Revit.Linter.FragileFamilyParametersDiagnostics;

internal sealed class FragileFamilyParametersDiagnosticRegistrationProvider(
    IServiceProvider serviceProvider,
    IElementVisualizationPipelineFactory visualizationPipelineFactory,
    IBuiltInDiagnosticStateProvider builtInStateProvider)
    : IDiagnosticRegistrationProvider
{
    private readonly ElementDiagnosticRegistrationComposer _composer =
        new(serviceProvider, visualizationPipelineFactory, builtInStateProvider);

    public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics() =>
        _composer.Compose(
            typeof(FragileFamilyParametersDiagnosticIdCollector),
            FragileFamilyParametersDiagnosticLocalizations.GetString("show_and_select_visualization"),
            FragileFamilyParametersDiagnosticLocalizations.GetString("open_view_visualization"));

    public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics() => [];
}
