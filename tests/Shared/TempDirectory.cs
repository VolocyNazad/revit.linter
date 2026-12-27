using System.IO;

namespace Revit.Linter.Testing;

/// <summary>
/// A unique temporary directory owned by a test. The directory is removed when the instance is disposed.
/// </summary>
public sealed class TempDirectory : IDisposable
{
    /// <summary>Creates the directory under the system temporary folder.</summary>
    /// <param name="owner">The test name that scopes the directory, normally the test class name.</param>
    public TempDirectory(string owner)
    {
        Path = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(), owner, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    /// <summary>Gets the absolute path of the created directory.</summary>
    public string Path { get; }

    /// <summary>Returns a path inside the directory.</summary>
    /// <param name="parts">The path segments below the directory.</param>
    /// <returns>The combined path.</returns>
    public string GetPath(params string[] parts)
    {
        string result = Path;
        foreach (string part in parts)
            result = System.IO.Path.Combine(result, part);
        return result;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
            // Best effort cleanup of a test directory.
        }
        catch (UnauthorizedAccessException)
        {
            // Best effort cleanup of a test directory.
        }
    }
}
