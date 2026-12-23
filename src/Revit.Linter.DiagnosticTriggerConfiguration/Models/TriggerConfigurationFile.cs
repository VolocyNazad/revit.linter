namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>
/// Trigger configuration file envelope: the format version, the shared defaults and the configured triggers.
/// </summary>
public sealed class TriggerConfigurationFile
{
    /// <summary>Gets the file format version.</summary>
    public int Version { get; init; }

    /// <summary>Gets the values inherited by triggers that do not specify their own.</summary>
    public TriggerSettings? Defaults { get; init; }

    /// <summary>Gets the configured triggers in file order.</summary>
    public List<TriggerConfiguration>? Triggers { get; init; }
}
