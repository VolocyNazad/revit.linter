namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Describes where a triggered run sends its report.</summary>
public sealed class TriggerReportDestination
{
    /// <summary>Gets the destination type: <c>local</c> or <c>http</c>.</summary>
    public string? Type { get; init; }

    /// <summary>Gets the output format, for example <c>html</c>, <c>csv</c>, <c>json</c> or <c>yaml</c>.</summary>
    public string? Format { get; init; }

    /// <summary>Gets the output folder and the file name template of a <c>local</c> destination.</summary>
    public string? Path { get; init; }

    /// <summary>Gets the absolute URL of an <c>http</c> or <c>https</c> destination.</summary>
    public string? Url { get; init; }
}
