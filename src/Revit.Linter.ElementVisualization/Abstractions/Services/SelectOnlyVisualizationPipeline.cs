using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementAccentor.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using Revit.Linter.ElementVisualization.Abstractions.Models;

namespace Revit.Linter.ElementVisualization.Abstractions.Services;

/// <summary>Selects the finding target without changing the view.</summary>
/// <remarks>For findings whose elements have no model geometry, where a show step would only move the view pointlessly.</remarks>
/// <param name="identity">The diagnostic identity associated with the pipeline.</param>
/// <param name="value">The user-facing pipeline name.</param>
/// <param name="services">The services that execute element accent operations.</param>
/// <param name="overrideElementGraphicsService">Applies per-element graphics.</param>
/// <param name="overrideFilterGraphicsService">Applies graphics through temporary filters.</param>
/// <param name="setCategoryVisibilityService">Leaves only the given categories visible.</param>
/// <param name="viewSettingsService">Temporarily changes whole-view settings.</param>
/// <param name="logger">Writes visualization lifecycle diagnostics.</param>
public abstract class SelectOnlyVisualizationPipeline(
    ElementDiagnosticId identity,
    string value,
    IEnumerable<IAccentElementsService> services,
    IOverrideElementGraphicsService overrideElementGraphicsService,
    IOverrideFilterGraphicsService overrideFilterGraphicsService,
    ISetCategoryVisibilityService setCategoryVisibilityService,
    IViewSettingsService viewSettingsService,
    ILogger logger)
    : ElementVisualizationPipelineBase(
        identity, value, services, overrideElementGraphicsService, overrideFilterGraphicsService,
        setCategoryVisibilityService, viewSettingsService, logger)
{
    /// <inheritdoc />
    protected override IReadOnlyList<ElementVisualizationStep> Steps { get; } =
        [new AccentElementsStep(
            AccentElementsType.SelectElements,
            [ElementVisualizationSetKeys.Target])];
}
