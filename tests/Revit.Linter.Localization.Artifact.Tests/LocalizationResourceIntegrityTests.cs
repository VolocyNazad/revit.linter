using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace Revit.Linter.Localization.Artifact.Tests;

public sealed class LocalizationResourceIntegrityTests
{
    private static readonly Regex PlaceholderRegex = new(
        @"(?<!\{)\{[^{}]+\}(?!\})",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex CultureFileRegex = new(
        @"\.([A-Za-z]{2,3}(?:-[A-Za-z0-9]{2,8})?)\.resx$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    [Fact]
    public void Russian_resources_match_neutral_keys_and_placeholders()
    {
        string sourceDirectory = Path.Combine(FindRepositoryRoot(), "src");
        string[] neutralFiles = Directory.GetFiles(sourceDirectory, "*.resx", SearchOption.AllDirectories)
            .Where(path => !IsBuildOutput(path) && !Path.GetFileNameWithoutExtension(path).Contains('.'))
            .ToArray();

        Assert.NotEmpty(neutralFiles);

        foreach (string neutralPath in neutralFiles)
        {
            string russianPath = Path.Combine(
                Path.GetDirectoryName(neutralPath)!,
                $"{Path.GetFileNameWithoutExtension(neutralPath)}.ru.resx");
            Assert.True(File.Exists(russianPath), $"Russian resource file was not found for {neutralPath}");

            IReadOnlyDictionary<string, string> neutral = ReadResources(neutralPath);
            IReadOnlyDictionary<string, string> russian = ReadResources(russianPath);

            Assert.Equal(
                neutral.Keys.OrderBy(key => key, StringComparer.Ordinal),
                russian.Keys.OrderBy(key => key, StringComparer.Ordinal));
            foreach (string key in neutral.Keys)
            {
                Assert.Equal(
                    GetPlaceholders(neutral[key]),
                    GetPlaceholders(russian[key]));
            }
        }
    }

    [Fact]
    public void Satellites_have_neutral_resources_and_supported_cultures()
    {
        string root = FindRepositoryRoot();
        string[] resourceFiles = GetSourceResourceFiles(root);

        foreach (string path in resourceFiles)
        {
            Match match = CultureFileRegex.Match(Path.GetFileName(path));
            if (!match.Success) continue;

            string culture = match.Groups[1].Value;
            Assert.True(
                string.Equals(culture, "ru", StringComparison.Ordinal),
                $"Unsupported resource culture '{culture}' in {path}");

            string neutralPath = path.Substring(0, path.Length - ".ru.resx".Length) + ".resx";
            Assert.True(File.Exists(neutralPath), $"Neutral resource file was not found for {path}");
        }
    }

    [Fact]
    public void Source_resources_have_unique_keys_and_non_empty_values()
    {
        string root = FindRepositoryRoot();
        string[] resourceFiles = GetSourceResourceFiles(root);

        Assert.NotEmpty(resourceFiles);

        foreach (string path in resourceFiles)
        {
            XElement[] entries = XDocument.Load(path).Root!.Elements("data").ToArray();
            Assert.NotEmpty(entries);

            foreach (XElement entry in entries)
            {
                string key = entry.Attribute("name")?.Value ?? string.Empty;
                Assert.False(string.IsNullOrWhiteSpace(key), $"An empty resource key was found in {path}");
                string value = entry.Element("value")?.Value ?? string.Empty;
                Assert.False(string.IsNullOrWhiteSpace(value), $"The resource value '{key}' is empty in {path}");
            }

            string[] duplicateKeys = entries
                .GroupBy(entry => entry.Attribute("name")!.Value, StringComparer.Ordinal)
                .Where(group => group.Count() > 1)
                .Select(group => group.Key)
                .ToArray();
            Assert.Empty(duplicateKeys);
        }
    }

    [Fact]
    public void Every_source_resource_has_a_unique_logical_name()
    {
        string root = FindRepositoryRoot();
        string[] resourceFiles = GetSourceResourceFiles(root);

        Assert.NotEmpty(resourceFiles);

        string?[] mappedNames = resourceFiles
            .Select(path => TryGetLogicalName(path, root))
            .ToArray();
        Assert.All(mappedNames, name => Assert.NotNull(name));

        string[] neutralFiles = resourceFiles
            .Where(path => !path.EndsWith(".ru.resx", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        string[] neutralLogicalNames = neutralFiles
            .Select(path => TryGetLogicalName(path, root)!)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(neutralFiles.Length, neutralLogicalNames.Length);
        Assert.Equal(
            neutralLogicalNames.Length,
            neutralLogicalNames.Distinct(StringComparer.Ordinal).Count());
        Assert.All(neutralLogicalNames, name => Assert.StartsWith("Revit.Linter.Localization.", name, StringComparison.Ordinal));

        foreach (string russianPath in resourceFiles.Where(path => path.EndsWith(".ru.resx", StringComparison.OrdinalIgnoreCase)))
        {
            string neutralPath = russianPath.Substring(0, russianPath.Length - ".ru.resx".Length) + ".resx";
            Assert.Equal(TryGetLogicalName(neutralPath, root), TryGetLogicalName(russianPath, root));
        }
    }

    private static string[] GetSourceResourceFiles(string root) => Directory.GetFiles(
        Path.Combine(root, "src"),
        "*.resx",
        SearchOption.AllDirectories)
        .Where(path => !IsBuildOutput(path))
        .ToArray();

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
        return string.Join(".", parts);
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

    private static IReadOnlyDictionary<string, string> ReadResources(string path) =>
        XDocument.Load(path)
            .Root!
            .Elements("data")
            .ToDictionary(
                element => element.Attribute("name")!.Value,
                element => element.Element("value")?.Value ?? string.Empty,
                StringComparer.Ordinal);

    private static string[] GetPlaceholders(string value) => PlaceholderRegex
        .Matches(value)
        .Cast<Match>()
        .Select(match => match.Value)
        .OrderBy(placeholder => placeholder, StringComparer.Ordinal)
        .ToArray();

    private static bool IsBuildOutput(string path) => path
        .Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.None)
        .Any(segment => segment is "bin" or "obj");

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Revit.Linter.slnx")))
            directory = directory.Parent;

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("Could not find the Revit.Linter repository root.");
    }
}
