using Revit.Linter.ConfigurationPath.Abstractions.Services;
namespace Revit.Linter.DevDiagnostics;

/// <summary>Registers the empty checks that exercise the new-check and preview offers in a Debug build.</summary>
/// <remarks>
/// The checks exist only in a Debug build and produce no findings. Their codes are not in the localization
/// resources on purpose: they are development tools, not product features. To see an offer, remove the code
/// from <c>knownCodes</c> in <c>newDiagnostics.yml</c> and restart.
/// </remarks>
internal sealed class DevDiagnosticRegistrationProvider(IBuiltInDiagnosticStateProvider builtInStateProvider)
    : IDiagnosticRegistrationProvider
{
    /// <summary>Gets the code of the regular check that exercises the new-check offer.</summary>
    internal const string NewCheckCode = "DEV001";

    /// <summary>Gets the code of the preview check that exercises the preview offers.</summary>
    internal const string PreviewCheckCode = "DEV002";

    /// <summary>Gets the code of the preview check that is new on every Debug start, so both marks show together.</summary>
    internal const string NewPreviewCheckCode = "DEV003";

    /// <inheritdoc />
    public IEnumerable<ElementDiagnosticRegistration> GetElementDiagnostics() => [];

    /// <inheritdoc />
    public IEnumerable<DocumentDiagnosticRegistration> GetDocumentDiagnostics()
    {
        yield return CreateRegistration(
            NewCheckCode, "DEV: new check (does nothing)", isPreview: false);
        yield return CreateRegistration(
            PreviewCheckCode, "DEV: preview check (does nothing)", isPreview: true);
        yield return CreateRegistration(
            NewPreviewCheckCode, "DEV: new preview check (does nothing)", isPreview: true);
    }

    private DocumentDiagnosticRegistration CreateRegistration(
        string code,
        string description,
        bool isPreview)
    {
        var identity = new DocumentDiagnosticId(
            code,
            description,
            description,
            DiagnosticSeverity.Message,
            isActive: true,
            isObsolete: false,
            obsoleteDescription: string.Empty,
            systemTags: [DiagnosticTags.BuiltIn, DiagnosticTags.Project],
            isPreview: isPreview);
        return new DocumentDiagnosticRegistration(
            identity,
            new DevDocumentDiagnostic(identity),
            new DevDocumentFilter(identity),
            builtInStateProvider.GetState(code, identity.DefaultSeverity, identity.IsActive),
            [],
            builtInStateProvider.ConfigurationPath)
        {
            Documentation = new("Built-in document checks", "Встроенные проверки документа"),
        };
    }

    private sealed class DevDocumentDiagnostic(DocumentDiagnosticId identity) : IDocumentDiagnostic
    {
        public DocumentDiagnosticId Identity => identity;

        public IEnumerable<DiagnosticFeedback> Execute(Document targetDocument) => [];
    }

    private sealed class DevDocumentFilter(DocumentDiagnosticId identity) : IDocumentDiagnosticFilter
    {
        public DocumentDiagnosticId Identity => identity;

        public bool IsRelevantFor(Document document) => true;
    }
}
