using IDotUnderstand;
using System.IO;
using System.Reflection;

namespace Revit.Linter.Infrastructure.Services;

internal static class AssemblyLoadService
{
    private const string LocalizationResourcesAssemblyName = "Revit.Linter.Localization.Resources";
    private static readonly IEnumerable<string> Troubled = [
            "Microsoft.Xaml.Behaviors",
            "Humanizer",
            LocalizationResourcesAssemblyName,
        ];
    public static void LoadAssemblies()
    {
        foreach (string name in Troubled)
        {
            Assembly? loaded = LoadAssembly(name);
            if (loaded is not null && string.Equals(name, LocalizationResourcesAssemblyName, StringComparison.Ordinal))
                LocalizationResourceReader.UseResourcesFrom(loaded);
        }
    }
    private static Assembly? LoadAssembly(string targetName)
    {
        string? location = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        if (!Directory.Exists(location)) return null;

        string? target = Directory.GetFiles(location)
            .Where(i => string.Equals(Path.GetExtension(i), ".dll", StringComparison.OrdinalIgnoreCase))
            .FirstOrDefault(i => Path.GetFileNameWithoutExtension(i) == targetName);

        if (target is null) return null;

        AssemblyName targetAssemblyName = AssemblyName.GetAssemblyName(target);
        Assembly? loaded = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => AssemblyName.ReferenceMatchesDefinition(assembly.GetName(), targetAssemblyName));

        // Revit does not probe the add-in directory reliably, so these dependencies and the implicit
        // localization resource assembly must be loaded from the exact deployment path first.
#pragma warning disable S3885
        return loaded ?? Assembly.LoadFrom(target);
#pragma warning restore S3885
    }
}
