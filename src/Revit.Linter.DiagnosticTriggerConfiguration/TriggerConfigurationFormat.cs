namespace Revit.Linter.DiagnosticTriggerConfiguration;

/// <summary>
/// Defines the trigger configuration file format.
/// </summary>
/// <remarks>
/// Version 1 is the single-file format of <c>triggers.config.yaml</c>. The file is optional: a missing
/// file means no trigger is configured. A file with a version newer than the running product is refused
/// when it is loaded, so compatibility checks have a reliable signal.
/// </remarks>
public static class TriggerConfigurationFormat
{
    /// <summary>Gets the trigger configuration file name.</summary>
    public const string FileName = "triggers.config.yaml";

    /// <summary>Gets the trigger configuration file format version this product reads.</summary>
    public const int SupportedVersion = 1;
}
