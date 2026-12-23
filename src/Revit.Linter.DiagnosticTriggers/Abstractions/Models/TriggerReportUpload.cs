namespace Revit.Linter.DiagnosticTriggers.Abstractions.Models;

/// <summary>Contains one rendered trigger report ready to be sent to a remote destination.</summary>
/// <param name="Url">The absolute destination URL.</param>
/// <param name="TriggerName">The trigger name for logs and receiving services.</param>
/// <param name="DocumentTitle">The title of the checked document.</param>
/// <param name="Format">The canonical report format identifier.</param>
/// <param name="ContentType">The media type of the UTF-8 report bytes.</param>
/// <param name="Content">The rendered report bytes.</param>
public sealed record TriggerReportUpload(
    Uri Url,
    string TriggerName,
    string DocumentTitle,
    string Format,
    string ContentType,
    byte[] Content);
