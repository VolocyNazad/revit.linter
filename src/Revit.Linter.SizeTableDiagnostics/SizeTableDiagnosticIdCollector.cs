namespace Revit.Linter.SizeTableDiagnostics;

internal static class SizeTableDiagnosticIdCollector
{
    public static readonly DocumentDiagnosticId UnusedSizeTables =
        Create("DOC002", DiagnosticSeverity.Warning);
    public static readonly DocumentDiagnosticId MissingSizeTable =
        Create("DOC005", DiagnosticSeverity.Warning);
    public static readonly DocumentDiagnosticId MissingSizeTableColumn =
        Create("DOC006", DiagnosticSeverity.Warning);
    public static readonly DocumentDiagnosticId UnresolvedSizeTableArgument =
        Create("DOC007", DiagnosticSeverity.Message);

    /// <summary>Creates the identity of a built-in size-table check that is still in preview.</summary>
    /// <param name="code">The stable diagnostic code.</param>
    /// <param name="severity">The default severity.</param>
    /// <returns>The identity with the preview flag set and the derived preview tag.</returns>
    internal static DocumentDiagnosticId CreatePreview(string code, DiagnosticSeverity severity) =>
        Create(code, severity, isPreview: true);

    private static DocumentDiagnosticId Create(string code, DiagnosticSeverity severity) =>
        Create(code, severity, isPreview: false);

    private static DocumentDiagnosticId Create(string code, DiagnosticSeverity severity, bool isPreview) => new(
        code,
        SizeTableDiagnosticLocalizations.GetString($"{code}_description"),
        SizeTableDiagnosticLocalizations.GetString($"{code}_message"),
        severity,
        true,
        false,
        string.Empty,
        systemTags: [DiagnosticTags.BuiltIn, DiagnosticTags.Family],
        isPreview: isPreview);
}
