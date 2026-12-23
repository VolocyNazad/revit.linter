namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Describes one compiled report destination of a trigger.</summary>
/// <param name="Type">The destination type: <c>local</c> or <c>http</c>.</param>
/// <param name="Format">The configured format, or <see langword="null"/> to use the default.</param>
/// <param name="PathTemplate">The output folder and file name template of a local destination.</param>
/// <param name="Url">The absolute URL of an HTTP destination.</param>
internal sealed record CompiledTriggerReportDestination(
    string Type,
    string? Format,
    string? PathTemplate,
    string? Url = null);
