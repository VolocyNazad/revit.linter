namespace Revit.Linter.Core.Abstractions.Models;

/// <summary>Defines the stable identity and default behavior of an element diagnostic.</summary>
/// <param name="code">The stable user-facing diagnostic code.</param>
/// <param name="description">The diagnostic description.</param>
/// <param name="messageFormat">The finding message template.</param>
/// <param name="defaultSeverity">The severity used when no override exists.</param>
/// <param name="isActive">Whether the diagnostic is enabled by default.</param>
/// <param name="isObsolete">Whether the diagnostic is retained only for compatibility.</param>
/// <param name="obsoleteDescription">Guidance for replacing an obsolete diagnostic.</param>
/// <param name="systemTags">The trusted system tags the product sets; <see langword="null"/> when it has none.</param>
/// <param name="tags">The user tags used to find the diagnostic; <see langword="null"/> when it has none.</param>
/// <param name="isPreview">Whether the diagnostic is still in preview; the <c>Preview</c> tag is derived from it.</param>
/// <param name="runsOnDemand">Whether the diagnostic runs only on an explicit request and never during a live refresh.</param>
public sealed class ElementDiagnosticId(
    string code,
    string description,
    string messageFormat,
    DiagnosticSeverity defaultSeverity,
    bool isActive,
    bool isObsolete,
    string obsoleteDescription,
    IEnumerable<string>? systemTags = null,
    IEnumerable<string>? tags = null,
    bool isPreview = false,
    bool runsOnDemand = false)
    : DiagnosticIdentity(
        code,
        description,
        messageFormat,
        defaultSeverity,
        isActive,
        isObsolete,
        obsoleteDescription,
        systemTags,
        tags,
        isPreview,
        runsOnDemand);
