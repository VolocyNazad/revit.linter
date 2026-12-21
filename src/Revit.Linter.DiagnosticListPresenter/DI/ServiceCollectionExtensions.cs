using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Services;
using Revit.Linter.DiagnosticListPresenter.Views;
using MVVM.DependencyInjection;
using Revit.Linter.DiagnosticListPresenter.ViewModels;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

namespace Revit.Linter.DiagnosticListPresenter.DI;

/// <summary>
/// Registers the diagnostic-list presentation module.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds the shared diagnostic-list view and transient diagnostic item view models.
        /// </summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddDiagnosticListPresenterModule()
            => services
                .AddView<DiagnosticListView>(ServiceLifetime.Singleton)
                .AddSingleton<IDiagnosticListFilterReset>(
                    provider => provider.GetRequiredService<DiagnosticListViewModel>())
                .AddSingleton<INewDiagnosticOffer, NewDiagnosticOffer>()
                .AddSingleton<PreviewMode>()
                .AddSingleton<IPreviewMode>(provider => provider.GetRequiredService<PreviewMode>())
                .AddSingleton<IDiagnosticCatalogChangeSource>(provider => provider.GetRequiredService<PreviewMode>())
                .AddTransient<DiagnosticItemViewModel>()
        ;
    }
}
