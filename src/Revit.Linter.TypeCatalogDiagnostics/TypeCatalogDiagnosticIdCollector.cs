namespace Revit.Linter.TypeCatalogDiagnostics;

internal static class TypeCatalogDiagnosticIdCollector
{
    public static readonly ElementDiagnosticId ManyFamilyTypes = Create("SHRD0046", DiagnosticSeverity.Message);
    public static readonly ElementDiagnosticId FamilyTypesMissingFromCatalog = Create("SHRD0047", DiagnosticSeverity.Warning);
    public static readonly ElementDiagnosticId FamilyTypeCatalogInUse = Create("SHRD0048", DiagnosticSeverity.Message);
    public static readonly ElementDiagnosticId FamilyTypeCatalogMissingParameters = Create("SHRD0049", DiagnosticSeverity.Warning);

    /// <summary>Creates the identity of a built-in type-catalog check that is still in preview.</summary>
    /// <param name="code">The stable diagnostic code.</param>
    /// <param name="severity">The default severity.</param>
    /// <returns>The identity with the preview flag set and the derived preview tag.</returns>
    internal static ElementDiagnosticId CreatePreview(string code, DiagnosticSeverity severity) =>
        Create(code, severity, isPreview: true);

    private static ElementDiagnosticId Create(string code, DiagnosticSeverity severity) =>
        Create(code, severity, isPreview: false);

    private static ElementDiagnosticId Create(string code, DiagnosticSeverity severity, bool isPreview)
    {
        List<string> tags = [DiagnosticTags.BuiltIn];
        if (DiagnosticTags.DisciplineForCode(code) is { } discipline) tags.Add(discipline);
        tags.Add(DiagnosticTags.Family);

        return new(
            code,
            TypeCatalogDiagnosticLocalizations.GetString($"{code}_description"),
            TypeCatalogDiagnosticLocalizations.GetString($"{code}_message"),
            severity,
            true,
            false,
            string.Empty,
            systemTags: tags,
            isPreview: isPreview);
    }
}
