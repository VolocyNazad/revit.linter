using Revit.Context.Abstractions.Services;
using Revit.Linter.BatchCheckPresenter.Abstractions.Services;
using System.Reflection;

namespace Revit.Linter.BatchCheckPresenter.Services;

/// <summary>Reads the versions a report records from the running Revit session and the add-in assembly.</summary>
internal sealed class RevitReportEnvironment(IRevitContext revitContext) : IReportEnvironment
{
    public string RevitVersion => revitContext.ControlledApplication?.VersionNumber ?? string.Empty;

    public string RevitBuild => revitContext.ControlledApplication?.VersionBuild ?? string.Empty;

    public string AddInVersion
    {
        get
        {
            Assembly assembly = typeof(RevitReportEnvironment).Assembly;
            return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? assembly.GetName().Version?.ToString()
                ?? string.Empty;
        }
    }
}
