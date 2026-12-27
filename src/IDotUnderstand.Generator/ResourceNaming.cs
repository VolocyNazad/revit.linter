using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;

namespace IDotUnderstand.Generator;

internal static class ResourceNaming
{
    private static readonly ConcurrentDictionary<string, bool> CultureNameCache = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsNeutralResource(string path)
    {
        string fileName = Path.GetFileName(path);
        if (!fileName.EndsWith(".resx", StringComparison.OrdinalIgnoreCase)) return false;

        string stem = fileName.Substring(0, fileName.Length - ".resx".Length);
        int separator = stem.LastIndexOf('.');
        if (separator < 0) return true;

        string cultureName = stem.Substring(separator + 1);
        return !IsCultureName(cultureName);
    }

    public static bool TryGetBaseName(string path, LocalizationOptions options, out string baseName)
    {
        baseName = string.Empty;
        if (!IsNeutralResource(path)) return false;
        if (!TryGetRelativePath(path, options.SourceFolderPrefix, out string relative)) return false;

        if (!relative.EndsWith(".resx", StringComparison.OrdinalIgnoreCase)) return false;
        relative = relative.Substring(0, relative.Length - ".resx".Length);

        string[] segments = relative.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2) return false;

        string project = segments[0];
        string name = segments[segments.Length - 1];
        int directoryStart = 1;
        int directoryEnd = segments.Length - 1;

        string? prefix = GetProjectPrefix(project, options);
        if (prefix is null) return false;

        bool isRootProject = string.Equals(project, options.RootNamespace, StringComparison.Ordinal)
            && !string.Equals(project, options.LocalizationAssemblyName, StringComparison.Ordinal);
        if (isRootProject
            && directoryStart < directoryEnd
            && string.Equals(segments[directoryStart], "Resources", StringComparison.Ordinal))
        {
            directoryStart++;
        }

        StringBuilder builder = new(prefix);
        for (int index = directoryStart; index < directoryEnd; index++)
            builder.Append('.').Append(segments[index]);
        builder.Append('.').Append(name);
        baseName = builder.ToString();
        return true;
    }

    public static string GetResourceBaseName(ITypeSymbol type) =>
        type.ContainingNamespace.IsGlobalNamespace
            ? type.Name
            : $"{type.ContainingNamespace.ToDisplayString()}.{type.Name}";

    public static string ToLookupBaseName(string resourceBaseName, LocalizationOptions options)
    {
        string suffix;
        if (resourceBaseName.StartsWith(options.ResourcePrefix, StringComparison.Ordinal))
            suffix = resourceBaseName.Substring(options.ResourcePrefix.Length);
        else if (resourceBaseName.StartsWith(options.RootProjectPrefix, StringComparison.Ordinal))
            suffix = resourceBaseName.Substring(options.RootProjectPrefix.Length);
        else
            suffix = resourceBaseName;

        return options.ResourcePrefix + suffix;
    }

    private static bool IsCultureName(string cultureName)
    {
        return CultureNameCache.GetOrAdd(cultureName, static name =>
        {
            try
            {
                CultureInfo.GetCultureInfo(name);
                return true;
            }
            catch (CultureNotFoundException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        });
    }

    private static bool TryGetRelativePath(string path, string sourcePrefix, out string relative)
    {
        string normalized = path.Replace('\\', '/');
        if (normalized.StartsWith(sourcePrefix, StringComparison.Ordinal))
        {
            relative = normalized.Substring(sourcePrefix.Length);
            return true;
        }

        int sourceIndex = normalized.IndexOf("/" + sourcePrefix, StringComparison.Ordinal);
        if (sourceIndex < 0)
        {
            relative = string.Empty;
            return false;
        }

        relative = normalized.Substring(sourceIndex + sourcePrefix.Length + 1);
        return true;
    }

    private static string? GetProjectPrefix(string project, LocalizationOptions options)
    {
        if (string.Equals(project, options.LocalizationAssemblyName, StringComparison.Ordinal))
            return options.LocalizationNamespace;
        if (string.Equals(project, options.RootNamespace, StringComparison.Ordinal))
            return options.LocalizationNamespace;
        if (project.StartsWith(options.RootProjectPrefix, StringComparison.Ordinal))
            return options.LocalizationNamespace + "." + project.Substring(options.RootProjectPrefix.Length);
        return null;
    }
}
