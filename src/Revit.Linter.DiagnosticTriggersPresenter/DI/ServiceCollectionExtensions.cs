using Microsoft.Extensions.DependencyInjection;
using MVVM.DependencyInjection;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DiagnosticTriggersPresenter.Services;
using Revit.Linter.DiagnosticTriggersPresenter.Views;

namespace Revit.Linter.DiagnosticTriggersPresenter.DI;

/// <summary>Registers the presentation services of the diagnostic triggers.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Adds the trigger confirmation prompt service.</summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddDiagnosticTriggersPresenterModule() => services
            .AddView<TriggerListView>(ServiceLifetime.Singleton)
            .AddSingleton<ITriggerPromptService, TriggerPromptService>()
        ;
    }
}
