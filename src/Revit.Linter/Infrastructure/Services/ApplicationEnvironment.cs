using Revit.Context.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Services;
using System.Reflection;

namespace Revit.Linter.Infrastructure.Services;

/// <summary>Reads the Revit and add-in versions of the running application from the host context.</summary>
internal sealed class ApplicationEnvironment(IRevitContext revitContext) : IApplicationEnvironment
{
    /// <inheritdoc />
    public string RevitVersion => revitContext.ControlledApplication?.VersionNumber ?? string.Empty;

    /// <inheritdoc />
    public string RevitBuild => revitContext.ControlledApplication?.VersionBuild ?? string.Empty;

    /// <inheritdoc />
    public string AddInVersion
    {
        get
        {
            Assembly assembly = typeof(ApplicationEnvironment).Assembly;
            return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? assembly.GetName().Version?.ToString()
                ?? string.Empty;
        }
    }
}