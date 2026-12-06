using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Services;

namespace Revit.Linter.Presentation.DI;

/// <summary>
/// Registers the per-user presentation state of the linter tables and notices.
/// </summary>
public static class PresentationStateServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds the service that remembers and applies the column visibility of the linter tables.
        /// </summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddTableColumnsModule()
            => services.AddSingleton<ITableColumnsService, TableColumnsService>();

        /// <summary>
        /// Adds the service that remembers the search, the filters and the sort order of the linter tables.
        /// </summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddTableStateModule()
            => services.AddSingleton<ITableStateService, TableStateService>();

        /// <summary>
        /// Adds the service that remembers the notices the user asked not to show again.
        /// </summary>
        /// <returns>The same service collection so that additional registrations can be chained.</returns>
        public IServiceCollection AddSuppressedNoticesModule()
            => services.AddSingleton<ISuppressedNotices, SuppressedNotices>();
    }
}
