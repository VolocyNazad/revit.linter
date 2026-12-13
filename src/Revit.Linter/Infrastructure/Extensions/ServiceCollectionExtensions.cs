using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Core.Abstractions;
using Revit.Linter.SerilogEnrichers;
using Serilog;
using Serilog.Events;
using System.Diagnostics;
using System.IO;

namespace Revit.Linter.Infrastructure.Extensions;

internal static class ServiceCollectionExtensions
{
    private const long LogFileSizeLimitBytes = 20 * 1024 * 1024;
    private const int RetainedLogFileCountLimit = 14;

    /// <summary>Gets the per-user directory that receives the add-in log files.</summary>
    internal static string LogDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        ProductIdentity.CompanyDirectoryName,
        ProductIdentity.ProductDirectoryName,
        ProductIdentity.LogsFolderName);

    extension(IServiceCollection services)
    {
        public IServiceCollection AddAndConfigureSerilog(IHostEnvironment environment)
        {
            string logDirectory = LogDirectory;
            Directory.CreateDirectory(logDirectory);
            string logPath = Path.Combine(logDirectory, "revit-linter-.log");

            // A Debug build is the development build of this add-in, so it keeps routine per-element
            // details in the log even when the host environment is not Development.
            LogEventLevel minimumLevel =
#if DEBUG
                LogEventLevel.Debug;
#else
                environment.IsDevelopment() ? LogEventLevel.Debug : LogEventLevel.Information;
#endif

            var loggerConfiguration = new LoggerConfiguration()
                .MinimumLevel.Is(minimumLevel)
                .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .Enrich.WithProperty("isDebug", Debugger.IsAttached)
                .Enrich.FromLogContext()
                .Enrich.WithEnvironmentName()
                .Enrich.WithRevitContext(() => Program.TryGetService<IRevitContext>());
#if DEBUG
            loggerConfiguration
                .WriteTo.Console()
                .WriteTo.Debug();
#endif
            Log.Logger = loggerConfiguration
                .WriteTo.File(
                    logPath,
                    rollingInterval: RollingInterval.Day,
                    fileSizeLimitBytes: LogFileSizeLimitBytes,
                    rollOnFileSizeLimit: true,
                    retainedFileCountLimit: RetainedLogFileCountLimit)
                .CreateLogger();

            return services.AddSerilog(dispose: true);
        }
    }
}
