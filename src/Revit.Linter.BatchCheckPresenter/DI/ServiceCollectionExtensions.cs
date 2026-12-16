using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.BatchCheckPresenter.Abstractions.Services;
using Revit.Linter.BatchCheckPresenter.Infrastructure.Services;
using Revit.Linter.BatchCheckPresenter.Interactions.Abstractions;
using Revit.Linter.BatchCheckPresenter.Services;
using Revit.Linter.BatchCheckPresenter.ViewModels;

namespace Revit.Linter.BatchCheckPresenter.DI;

/// <summary>Registers the batch-check presenter and its host services.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Adds the batch check to the application service collection.</summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddBatchCheckPresenterModule() => services
            .AddSingleton<IBatchCheckRunner, BatchCheckRunner>()
            .AddSingleton<IRevitStepScheduler, RevitStepScheduler>()
            .AddSingleton<IRevitDocumentHost, RevitDocumentHost>()
            .AddSingleton<IFamilyFileDialogService, FamilyFileDialogService>()
            .AddSingleton<IUiDispatcher, WpfUiDispatcher>()
            .AddSingleton<IReportEnvironment, RevitReportEnvironment>()
            .AddSingleton<BatchCheckWindowFactory>()
            .AddSingleton<BatchCheck>()
            .AddSingleton<IBatchCheckPresenter>(provider => provider.GetRequiredService<BatchCheck>())
            .AddTransient<BatchCheckViewModel>()
        ;
    }
}
