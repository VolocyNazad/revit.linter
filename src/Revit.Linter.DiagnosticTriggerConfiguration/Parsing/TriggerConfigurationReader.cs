using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Parsing;

/// <summary>Reads a trigger configuration file.</summary>
/// <remarks>
/// The reader performs no semantic check. It returns <see langword="null"/> for a missing or empty
/// file and lets <see cref="YamlException"/> escape for a file that is not valid YAML.
/// </remarks>
public static class TriggerConfigurationReader
{
    private static readonly IDeserializer _deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .Build();

    /// <summary>Reads trigger configuration text.</summary>
    /// <param name="yaml">The configuration file content.</param>
    /// <returns>The parsed file, or <see langword="null"/> when the text is empty.</returns>
    /// <exception cref="YamlException">The text is not valid YAML.</exception>
    public static TriggerConfigurationFile? Read(string yaml)
    {
        if (string.IsNullOrWhiteSpace(yaml)) return null;
        return _deserializer.Deserialize<TriggerConfigurationFile>(yaml);
    }

    /// <summary>Reads one trigger configuration file from disk.</summary>
    /// <param name="path">The configuration file path.</param>
    /// <returns>The parsed file, or <see langword="null"/> when the file is missing or empty.</returns>
    /// <exception cref="YamlException">The file is not valid YAML.</exception>
    public static TriggerConfigurationFile? ReadFile(string path)
    {
        if (!File.Exists(path)) return null;
        return Read(File.ReadAllText(path));
    }

    /// <summary>Attempts to read a trigger configuration file and converts YAML parsing failures into a failed result.</summary>
    /// <param name="path">The configuration file path.</param>
    /// <param name="configuration">The parsed file, or <see langword="null"/> when the file is missing or empty.</param>
    /// <param name="error">The YAML parsing error when reading failed; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when the file was read successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryReadFile(
        string path,
        out TriggerConfigurationFile? configuration,
        out Exception? error)
    {
        try
        {
            configuration = ReadFile(path);
            error = null;
            return true;
        }
        catch (YamlException exception)
        {
            configuration = null;
            error = exception;
            return false;
        }
    }
}
