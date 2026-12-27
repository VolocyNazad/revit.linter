using Microsoft.Extensions.DependencyInjection;

namespace Revit.Linter.ElementContextMenu.DI;

/// <summary>Provides dependency-injection registration for the element context menu adapter.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Adds the Revit element context menu adapter to the application service collection.</summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddElementContextMenuModule() => services
            .AddSingleton<ElementContextMenuRegistration>();
    }
}
