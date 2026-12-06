using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;

/// <summary>Holds one finding of a checked file as plain data.</summary>
/// <param name="Code">The stable diagnostic code.</param>
/// <param name="Severity">The severity of the finding.</param>
/// <param name="Message">The rendered finding message.</param>
/// <param name="Created">The moment the finding was reported.</param>
/// <param name="IsObsolete">Whether the finding is obsolete.</param>
/// <param name="ObsoleteDescription">The reason the finding is obsolete, or <see langword="null"/>.</param>
/// <param name="TargetElementId">The target element identifier text, or <see langword="null"/> when unknown.</param>
/// <param name="DependencyElementIds">The dependency element identifier texts.</param>
/// <param name="Tags">The tags of the diagnostic that reported the finding.</param>
/// <remarks>
/// The message is rendered while the document is open, because its arguments name elements of that document.
/// Nothing here keeps a Revit object, so the findings outlive the document the check closed.
/// </remarks>
internal sealed record BatchCheckFinding(
    string Code,
    DiagnosticSeverity Severity,
    string Message,
    DateTime Created,
    bool IsObsolete,
    string? ObsoleteDescription,
    string? TargetElementId,
    IReadOnlyCollection<string> DependencyElementIds,
    IReadOnlyCollection<string> Tags);
