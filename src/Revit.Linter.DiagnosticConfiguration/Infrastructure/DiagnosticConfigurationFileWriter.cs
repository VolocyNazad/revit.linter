using Revit.Linter.Core.Abstractions;

namespace Revit.Linter.DiagnosticConfiguration.Infrastructure;

/// <summary>Writes diagnostic configuration text without losing the file's byte order mark.</summary>
public static class DiagnosticConfigurationFileWriter
{
    /// <summary>Writes configuration text to the path.</summary>
    /// <param name="path">The configuration file path.</param>
    /// <param name="text">The complete configuration file content.</param>
    public static void WriteAtomically(string path, string text) =>
        ConfigurationFileWriter.WriteAtomically(path, text);
}
