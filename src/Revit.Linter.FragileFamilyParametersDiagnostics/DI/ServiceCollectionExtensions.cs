using Microsoft.Extensions.DependencyInjection;

namespace Revit.Linter.FragileFamilyParametersDiagnostics.DI;

/// <summary>
/// Provides dependency-injection registration for fragile family parameter diagnostics.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the fragile family parameter diagnostic provider.
        /// </summary>
        /// <returns>The service collection for registration chaining.</returns>
        public IServiceCollection AddFragileFamilyParametersDiagnostics()
        {
            return services
                .AddSingleton<IDiagnosticRegistrationProvider, FragileFamilyParametersDiagnosticRegistrationProvider>();
        }
    }
}
