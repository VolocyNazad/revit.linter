using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Infrastructure.Services;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;
using Revit.Linter.PreviewFeaturesPresenter.Services;
using Revit.Linter.PreviewFeaturesPresenter.ViewModels;

namespace Revit.Linter.PreviewFeaturesPresenter.DI;

/// <summary>Registers the preview-feature mode, its windows and the batch check.</summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>Adds the preview features to the application service collection.</summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddPreviewFeaturesPresenterModule() => services
            .AddSingleton<PreviewFeaturesMode>()
            .AddSingleton<IPreviewFeaturesMode>(provider => provider.GetRequiredService<PreviewFeaturesMode>())
            .AddSingleton<IBatchCheckRunner, BatchCheckRunner>()
            .AddSingleton<IRevitStepScheduler, RevitStepScheduler>()
            .AddSingleton<IRevitDocumentHost, RevitDocumentHost>()
            .AddSingleton<IFamilyFileDialogService, FamilyFileDialogService>()
            .AddSingleton<IUiDispatcher, WpfUiDispatcher>()
            .AddSingleton<IReportEnvironment, RevitReportEnvironment>()
            .AddSingleton<PreviewFeaturesWindowFactory>()
            .AddSingleton<PreviewFeatures>()
            .AddSingleton<IPreviewFeatures>(provider => provider.GetRequiredService<PreviewFeatures>())
            .AddTransient<PreviewFeaturesSettingsViewModel>()
            .AddTransient<BatchCheckViewModel>()
        ;
    }
}
