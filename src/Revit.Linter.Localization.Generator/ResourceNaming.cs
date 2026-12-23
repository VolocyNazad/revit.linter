using System;
using System.IO;
using System.Text;

namespace Revit.Linter.Localization.Generator;

internal static class ResourceNaming
{
    private const string NeutralRootNamespace = "Revit.Linter.";
    private const string LocalizationNamespace = "Revit.Linter.Localization.";
    private const string LocalizationProject = "Revit.Linter.Localization";
    private const string MainProject = "Revit.Linter";

    public static bool IsNeutralResource(string path)
    {
        string fileName = Path.GetFileName(path);
        if (!fileName.EndsWith(".resx", StringComparison.OrdinalIgnoreCase)) return false;

        string stem = fileName.Substring(0, fileName.Length - ".resx".Length);
        int separator = stem.LastIndexOf('.');
        return separator < 0 || stem.Length - separator - 1 is not (2 or 5);
    }

    public static bool TryGetBaseName(string path, out string baseName)
    {
        baseName = string.Empty;
        if (!IsNeutralResource(path)) return false;

        string normalized = path.Replace('\\', '/');
        string relative;
        if (normalized.StartsWith("src/", StringComparison.Ordinal))
        {
            relative = normalized.Substring("src/".Length);
        }
        else
        {
            int srcIndex = normalized.IndexOf("/src/", StringComparison.Ordinal);
            if (srcIndex < 0) return false;
            relative = normalized.Substring(srcIndex + "/src/".Length);
        }

        if (!relative.EndsWith(".resx", StringComparison.OrdinalIgnoreCase)) return false;
        relative = relative.Substring(0, relative.Length - ".resx".Length);

        string[] segments = relative.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2) return false;

        string project = segments[0];
        string name = segments[segments.Length - 1];
        int directoryCount = segments.Length - 2;
        int directoryStart = 1;

        string prefix;
        if (string.Equals(project, LocalizationProject, StringComparison.Ordinal))
        {
            prefix = "Revit.Linter.Localization";
        }
        else if (string.Equals(project, MainProject, StringComparison.Ordinal))
        {
            prefix = "Revit.Linter.Localization";
            if (directoryCount > 0 && string.Equals(segments[directoryStart], "Resources", StringComparison.Ordinal))
            {
                directoryStart++;
                directoryCount--;
            }
        }
        else if (project.StartsWith(NeutralRootNamespace, StringComparison.Ordinal))
        {
            prefix = "Revit.Linter.Localization." + project.Substring(NeutralRootNamespace.Length);
        }
        else
        {
            return false;
        }

        StringBuilder builder = new(prefix);
        for (int index = 0; index < directoryCount; index++)
            builder.Append('.').Append(segments[directoryStart + index]);
        builder.Append('.').Append(name);
        baseName = builder.ToString();
        return true;
    }

    public static string ToLookupBaseName(string resourceBaseName)
    {
        string suffix;
        if (resourceBaseName.StartsWith(LocalizationNamespace, StringComparison.Ordinal))
            suffix = resourceBaseName.Substring(LocalizationNamespace.Length);
        else if (resourceBaseName.StartsWith(NeutralRootNamespace, StringComparison.Ordinal))
            suffix = resourceBaseName.Substring(NeutralRootNamespace.Length);
        else
            suffix = resourceBaseName;

        return LocalizationNamespace + suffix;
    }
}
