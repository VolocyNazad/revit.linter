namespace Revit.Linter.ConfigurationPath.Abstractions;

/// <summary>Builds a file path that is not in use yet.</summary>
public static class UniqueFilePath
{
    /// <summary>Returns the candidate path, or adds a numeric suffix until the path is free.</summary>
    /// <param name="candidate">The preferred file path.</param>
    /// <returns>A path that does not point to an existing file.</returns>
    public static string Create(string candidate) => Create(candidate, File.Exists);

    /// <summary>Returns the candidate path, or adds a numeric suffix until the path is free.</summary>
    /// <param name="candidate">The preferred file path.</param>
    /// <param name="fileExists">Tests whether a path already exists.</param>
    /// <returns>A path that does not point to an existing file.</returns>
    public static string Create(string candidate, Func<string, bool> fileExists)
    {
        if (!fileExists(candidate)) return candidate;

        string? directory = Path.GetDirectoryName(candidate);
        string name = Path.GetFileNameWithoutExtension(candidate);
        string extension = Path.GetExtension(candidate);
        int index = 2;
        string next;
        do
        {
            next = Path.Combine(directory ?? string.Empty, $"{name}-{index}{extension}");
            index++;
        }
        while (fileExists(next));

        return next;
    }
}
