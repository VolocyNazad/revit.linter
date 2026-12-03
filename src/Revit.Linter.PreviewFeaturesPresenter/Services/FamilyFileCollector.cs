using System.IO;

namespace Revit.Linter.PreviewFeaturesPresenter.Services;

/// <summary>Collects the family files of the selected folders.</summary>
/// <remarks>
/// A folder can hold thousands of files and a network share can refuse a subfolder, so the walk reads one
/// directory at a time and skips the one it cannot read. Reparse points are not followed, because a junction
/// can point back to a parent and make the walk endless. The caller decides whether subfolders are included.
/// </remarks>
internal static class FamilyFileCollector
{
    private const string FamilyPattern = "*.rfa";

    /// <summary>Collects the family files of a folder.</summary>
    /// <param name="folderPath">The folder to read.</param>
    /// <param name="includeSubfolders">Whether the subfolders are read too.</param>
    /// <returns>The distinct full paths of the family files, sorted by path.</returns>
    public static IReadOnlyList<string> Collect(string folderPath, bool includeSubfolders)
    {
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>();
        pending.Push(folderPath);
        while (pending.Count > 0)
        {
            string directory = pending.Pop();
            AddFiles(directory, files);
            if (!includeSubfolders) continue;

            foreach (string subdirectory in ReadSubfolders(directory))
                pending.Push(subdirectory);
        }

        return [.. files.OrderBy(path => path, StringComparer.OrdinalIgnoreCase)];
    }

    private static void AddFiles(string directory, HashSet<string> files)
    {
        try
        {
            foreach (string file in Directory.EnumerateFiles(directory, FamilyPattern, SearchOption.TopDirectoryOnly))
                files.Add(Path.GetFullPath(file));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // One unreadable folder must not stop the batch; the other folders still contribute files.
        }
    }

    private static IEnumerable<string> ReadSubfolders(string directory)
    {
        string[] subdirectories;
        try
        {
            subdirectories = Directory.GetDirectories(directory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return [];
        }

        var result = new List<string>(subdirectories.Length);
        foreach (string subdirectory in subdirectories)
        {
            try
            {
                if ((File.GetAttributes(subdirectory) & FileAttributes.ReparsePoint) != 0) continue;
                result.Add(subdirectory);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The subfolder disappeared or its attributes cannot be read; leave it out.
            }
        }

        return result;
    }
}
