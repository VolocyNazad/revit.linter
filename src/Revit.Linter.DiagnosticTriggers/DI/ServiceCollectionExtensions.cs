using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Services;
using Revit.Linter.Languages.DI;

namespace Revit.Linter.DiagnosticTriggers.DI;

/// <summary>Registers the diagnostic trigger runtime.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Adds the trigger configuration, report exporter and runtime coordinator.</summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddDiagnosticTriggersModule() => services
            .AddFormulaFactories()
            .AddSingleton<TriggerConfigurationService>()
            .AddSingleton<ITriggerConfigurationProblemSource>(provider => provider.GetRequiredService<TriggerConfigurationService>())
            .AddSingleton<ITriggerList>(provider => provider.GetRequiredService<TriggerConfigurationService>())
            .AddSingleton<TriggerReportDestinationWriter>()
            .AddSingleton<TriggerReportExporter>()
            .AddSingleton<DiagnosticTriggerCoordinator>()
            .AddSingleton<IDiagnosticTriggerRuntime>(provider => provider.GetRequiredService<DiagnosticTriggerCoordinator>())
        ;
    }
}
