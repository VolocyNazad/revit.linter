namespace Revit.Linter.DiagnosticReportExporting.Abstractions.Models;

/// <summary>Contains one rendered report ready to be written or sent to a destination.</summary>
/// <param name="Format">The canonical report format identifier, for example <c>json</c>.</param>
/// <param name="ContentType">The media type of the UTF-8 report bytes.</param>
/// <param name="Content">The rendered report bytes.</param>
public sealed record DiagnosticReportRenderedContent(
    string Format,
    string ContentType,
    byte[] Content);
