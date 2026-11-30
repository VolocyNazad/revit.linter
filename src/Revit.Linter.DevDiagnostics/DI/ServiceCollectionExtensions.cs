using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.DevDiagnostics.Services;

namespace Revit.Linter.DevDiagnostics.DI;

/// <summary>Registers the empty checks that exist only in a Debug build.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Adds the empty development checks for the new-check and preview offers.</summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddDevDiagnostics() => services
            .AddSingleton<IDiagnosticRegistrationProvider, DevDiagnosticRegistrationProvider>()
            .AddSingleton<DevDiagnosticOfferReset>();
    }
}
