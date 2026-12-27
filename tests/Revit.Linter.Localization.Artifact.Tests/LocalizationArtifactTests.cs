using System.Globalization;
using System.Reflection;
using System.Resources;
#if NET
using System.Runtime.Loader;
#endif
using Xunit;

namespace Revit.Linter.Localization.Artifact.Tests;

public sealed class LocalizationArtifactTests
{
    private const string ViewModelResourceBaseName =
        "Revit.Linter.Localization.DiagnosticReportPresenter.ViewModels.DiagnosticReportViewModel";
    private const string GlobalResourceBaseName = "Revit.Linter.Localization.GlobalLocalizations";
    private const string OpenedDocumentsResourceBaseName =
        "Revit.Linter.Localization.OpenedDocuments.ViewModels.OpenedDocumentsViewModel";
    private const string ElementDiagnosticsResourceBaseName =
        "Revit.Linter.Localization.ElementDiagnostics.ElementDiagnosticLocalizations";
    private const string DiagnosticSeverityResourceBaseName =
        "Revit.Linter.Localization.DiagnosticSeverityLocalizations";
    private const string DiagnosticTargetTypeResourceBaseName =
        "Revit.Linter.Localization.DiagnosticTargetTypeLocalizations";

    [Fact]
    public void Repacked_output_resolves_neutral_russian_and_fallback_resources()
    {
        string artifactDirectory = FindArtifactDirectory();
        string applicationAssemblyPath = Path.Combine(artifactDirectory, "Revit.Linter.dll");
        string resourcesAssemblyPath = Path.Combine(artifactDirectory, "Revit.Linter.Localization.Resources.dll");
        string russianSatellitePath = Path.Combine(
            artifactDirectory,
            "ru",
            "Revit.Linter.Localization.Resources.resources.dll");

        Assert.True(File.Exists(applicationAssemblyPath), $"Application assembly was not found: {applicationAssemblyPath}");
        Assert.True(File.Exists(resourcesAssemblyPath), $"Localization resources assembly was not found: {resourcesAssemblyPath}");
        Assert.True(File.Exists(russianSatellitePath), $"Russian satellite assembly was not found: {russianSatellitePath}");

        // Inspect the exact deployment assemblies in an isolated load context so identities already
        // loaded by the test host cannot satisfy or block the checks.
#if NET
        ArtifactLoadContext loadContext = new(artifactDirectory);
        try
        {
            Assembly applicationAssembly = loadContext.LoadFromAssemblyPath(applicationAssemblyPath);
            Assembly resourcesAssembly = loadContext.LoadFromAssemblyPath(resourcesAssemblyPath);
            Assembly russianSatelliteAssembly = loadContext.LoadFromAssemblyPath(russianSatellitePath);
            AssertArtifactAssemblies(applicationAssembly, resourcesAssembly, russianSatelliteAssembly);
        }
        finally
        {
            loadContext.Unload();
        }
#else
#pragma warning disable S3885
        Assembly applicationAssembly = Assembly.LoadFrom(applicationAssemblyPath);
        Assembly resourcesAssembly = Assembly.LoadFrom(resourcesAssemblyPath);
        Assembly russianSatelliteAssembly = Assembly.LoadFrom(russianSatellitePath);
#pragma warning restore S3885
        AssertArtifactAssemblies(applicationAssembly, resourcesAssembly, russianSatelliteAssembly);
#endif
    }

    private static void AssertArtifactAssemblies(
        Assembly applicationAssembly,
        Assembly resourcesAssembly,
        Assembly russianSatelliteAssembly)
    {
        NeutralResourcesLanguageAttribute? neutralLanguage =
            resourcesAssembly.GetCustomAttribute<NeutralResourcesLanguageAttribute>();
        Assert.NotNull(neutralLanguage);
        Assert.Equal("en", neutralLanguage.CultureName);

        string[] expectedResourceNames = GetExpectedResourceNames();
        Assert.Equal(
            expectedResourceNames,
            resourcesAssembly.GetManifestResourceNames().OrderBy(name => name, StringComparer.Ordinal));
        Assert.Equal(
            expectedResourceNames,
            russianSatelliteAssembly.GetManifestResourceNames().OrderBy(name => name, StringComparer.Ordinal));

        Type readerType = applicationAssembly.GetType(
            "IDotUnderstand.LocalizationResourceReader",
            throwOnError: true)!;
        readerType.GetMethod("UseResourcesFrom", [typeof(Assembly)])!
            .Invoke(null, [resourcesAssembly]);
        MethodInfo getString = readerType.GetMethod(
            "GetString",
            BindingFlags.Public | BindingFlags.Static)!;

        Assert.Equal("Reports:", ReadString(getString, ViewModelResourceBaseName, "reports_text", "en-US"));
        Assert.Equal("Отчеты:", ReadString(getString, ViewModelResourceBaseName, "reports_text", "ru"));
        Assert.Equal("Отчеты:", ReadString(getString, ViewModelResourceBaseName, "reports_text", "ru-RU"));
        Assert.Equal("Отчеты:", ReadString(getString, ViewModelResourceBaseName, "reports_text", "ru-KZ"));
        Assert.Equal("Reports:", ReadString(getString, ViewModelResourceBaseName, "reports_text", "de-DE"));

        Assert.Equal("Panes", ReadString(getString, GlobalResourceBaseName, "ribbonPanel_panes_name", "en-US"));
        Assert.Equal("Панели", ReadString(getString, GlobalResourceBaseName, "ribbonPanel_panes_name", "ru-RU"));
        Assert.Equal("Панели", ReadString(getString, GlobalResourceBaseName, "ribbonPanel_panes_name", "ru-KZ"));
        Assert.Equal("Panes", ReadString(getString, GlobalResourceBaseName, "ribbonPanel_panes_name", "de-DE"));

        Assert.Equal("All", ReadString(getString, OpenedDocumentsResourceBaseName, "allDocuments_text", "en-US"));
        Assert.Equal("Все", ReadString(getString, OpenedDocumentsResourceBaseName, "allDocuments_text", "ru-RU"));
        Assert.Equal("Delete unused material", ReadString(getString, ElementDiagnosticsResourceBaseName, "deleteUnusedMaterial_fix", "en-US"));
        Assert.Equal("Удалить неиспользуемый материал", ReadString(getString, ElementDiagnosticsResourceBaseName, "deleteUnusedMaterial_fix", "ru-RU"));
        Assert.Equal("Warning", ReadString(getString, DiagnosticSeverityResourceBaseName, "Warning", "en-US"));
        Assert.Equal("Предупреждение", ReadString(getString, DiagnosticSeverityResourceBaseName, "Warning", "ru-RU"));
        Assert.Equal("Document", ReadString(getString, DiagnosticTargetTypeResourceBaseName, "Document", "en-US"));
        Assert.Equal("Документ", ReadString(getString, DiagnosticTargetTypeResourceBaseName, "Document", "ru-RU"));
    }

#if NET
    private sealed class ArtifactLoadContext(string directory) : AssemblyLoadContext(isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName assemblyName)
        {
            foreach (Assembly loaded in Assemblies)
            {
                AssemblyName loadedName = loaded.GetName();
                if (string.Equals(loadedName.Name, assemblyName.Name, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(loadedName.CultureName, assemblyName.CultureName, StringComparison.OrdinalIgnoreCase))
                    return loaded;
            }

            if (!string.IsNullOrEmpty(assemblyName.CultureName))
            {
                string satellitePath = Path.Combine(directory, assemblyName.CultureName, $"{assemblyName.Name}.dll");
                if (File.Exists(satellitePath))
                    return LoadFromAssemblyPath(satellitePath);
            }

            string path = Path.Combine(directory, $"{assemblyName.Name}.dll");
            return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
        }
    }
#endif

    private static string ReadString(MethodInfo getString, string baseName, string key, string cultureName)
    {
        CultureInfo previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            return (string)getString.Invoke(null, [baseName, key])!;
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    private static string FindArtifactDirectory()
    {
        string configuration = typeof(LocalizationArtifactTests).Assembly
            .GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration
            ?? throw new InvalidOperationException("The test assembly has no build configuration metadata.");
        string root = FindRepositoryRoot();
        string configurationDirectory = Path.Combine(
            root,
            "src",
            "Revit.Linter",
            "bin",
            "x64",
            configuration);

        Assert.True(
            Directory.Exists(configurationDirectory),
            $"The add-in output directory was not found: {configurationDirectory}");

        string[] candidates = Directory.GetDirectories(configurationDirectory)
            .Where(directory => File.Exists(Path.Combine(directory, "Revit.Linter.dll")))
            .ToArray();

        Assert.Single(candidates);
        return candidates[0];
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Revit.Linter.slnx")))
            directory = directory.Parent;

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("Could not find the Revit.Linter repository root.");
    }

    private static string[] GetExpectedResourceNames()
    {
        string root = FindRepositoryRoot();
        string sourceDirectory = Path.Combine(root, "src");
        return Directory.GetFiles(sourceDirectory, "*.resx", SearchOption.AllDirectories)
            .Where(path => !path
                .Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.None)
                .Any(segment => segment is "bin" or "obj"))
            .Select(path => TryGetLogicalName(path, root))
            .Where(name => name is not null)
            .Select(name => name!)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    private static string? TryGetLogicalName(string path, string root)
    {
        string relative = ToRelativePath(root, path);
        if (!relative.StartsWith("src/", StringComparison.Ordinal)) return null;
        relative = relative.Substring("src/".Length);
        if (!relative.EndsWith(".resx", StringComparison.OrdinalIgnoreCase)) return null;
        relative = relative.Substring(0, relative.Length - ".resx".Length);

        string[] segments = relative.Split('/');
        if (segments.Length < 2) return null;
        string project = segments[0];
        string name = segments[segments.Length - 1];
        if (name.EndsWith(".ru", StringComparison.Ordinal))
            name = name.Substring(0, name.Length - ".ru".Length);

        IEnumerable<string> directories = segments.Skip(1).Take(segments.Length - 2);
        List<string> parts = [];
        if (project == "Revit.Linter.Localization.Resources")
        {
            parts.Add("Revit.Linter.Localization");
            parts.AddRange(directories);
        }
        else if (project == "Revit.Linter")
        {
            parts.Add("Revit.Linter.Localization");
            parts.AddRange(directories.Where(segment => segment != "Resources"));
        }
        else if (project.StartsWith("Revit.Linter.", StringComparison.Ordinal))
        {
            parts.Add("Revit.Linter.Localization");
            parts.Add(project.Substring("Revit.Linter.".Length));
            parts.AddRange(directories);
        }
        else
        {
            return null;
        }

        parts.Add(name);
        return string.Join(".", parts) + ".resources";
    }

    private static string ToRelativePath(string root, string path)
    {
        string rootPath = Path.GetFullPath(root).TrimEnd(
            Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(path);
        if (!fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
            return fullPath.Replace('\\', '/');
        return fullPath.Substring(rootPath.Length).Replace('\\', '/');
    }
}
