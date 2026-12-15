using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementHeatmap.Services;

namespace Revit.Linter.ElementHeatmap.DI;

/// <summary>Registers the findings heat map composition services.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Adds the findings heat map to the application service collection.</summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddElementHeatmap() => services
            .AddSingleton<IElementHeatmapService, ElementHeatmapService>();
    }
}
