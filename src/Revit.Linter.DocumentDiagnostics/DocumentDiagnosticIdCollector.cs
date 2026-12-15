using System.Reflection;

namespace Revit.Linter.DocumentDiagnostics;

internal static class DocumentDiagnosticIdCollector
{
    // Every built-in diagnostic carries the BuiltIn tag plus the document-kind tags that mirror its
    // document filter: a check that rejects family documents gets Project, one that only accepts them
    // gets Family, and a check that runs in both gets both tags.
    private static readonly string[] ProjectAndFamily = [DiagnosticTags.Project, DiagnosticTags.Family];

    public static readonly DocumentDiagnosticId StartingViewNotSet = Create("DOC001", DiagnosticSeverity.Message, DiagnosticTags.Project);
    public static readonly DocumentDiagnosticId RevitWarnings = Create("RVT001", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly DocumentDiagnosticId PreviewNotSet = Create("DOC003", DiagnosticSeverity.Message, ProjectAndFamily);
    public static readonly DocumentDiagnosticId DuplicateProjectParameterNames = Create("DOC004", DiagnosticSeverity.Warning, DiagnosticTags.Project);
    public static readonly DocumentDiagnosticId PerformanceAdviser = Create("RVT002", DiagnosticSeverity.Warning, ProjectAndFamily);

    private static readonly Lazy<IReadOnlyList<DocumentDiagnosticId>> _allDiagnosticIds =
        new(typeof(DocumentDiagnosticIdCollector)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(DocumentDiagnosticId))
            .Select(field => (DocumentDiagnosticId)field.GetValue(null)!).Where(i => i is not null)
            .ToList);

    internal static IReadOnlyList<DocumentDiagnosticId> GetAllDiagnosticIds() => _allDiagnosticIds.Value;

    /// <summary>Creates the identity of a built-in document check that is still in preview.</summary>
    /// <param name="code">The stable diagnostic code.</param>
    /// <param name="severity">The default severity.</param>
    /// <param name="systemTags">The applicability tags the check declares.</param>
    /// <returns>The identity with the preview flag set and the derived preview tag.</returns>
    internal static DocumentDiagnosticId CreatePreview(
        string code, DiagnosticSeverity severity, params string[] systemTags) =>
        Create(code, severity, isPreview: true, systemTags);

    private static DocumentDiagnosticId Create(string code, DiagnosticSeverity severity, params string[] systemTags) =>
        Create(code, severity, isPreview: false, systemTags);

    private static DocumentDiagnosticId Create(
        string code, DiagnosticSeverity severity, bool isPreview, string[] systemTags) => new(
        code,
        DocumentDiagnosticLocalizations.GetString($"{code}_description"),
        DocumentDiagnosticLocalizations.GetString($"{code}_message"),
        severity,
        true,
        false,
        string.Empty,
        systemTags: [DiagnosticTags.BuiltIn, .. systemTags],
        isPreview: isPreview);
}
