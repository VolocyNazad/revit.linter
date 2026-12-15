namespace Revit.Linter.FragileFamilyParametersDiagnostics;

internal static class FragileFamilyParametersDiagnosticIdCollector
{
    // Probes change the family and rebuild its geometry, so the check runs only when the user
    // starts the checks and never during a live refresh. The result is a report about the parameter
    // values, not a defect, so it is a message. The search does not find every fragile case yet, so
    // the check is a preview check as well: an unfinished search must not pass for a complete answer.
    public static readonly ElementDiagnosticId FragileFamilyParameters =
        CreatePreviewOnDemand("SHRD0043", DiagnosticSeverity.Message, DiagnosticTags.Family);

    private static ElementDiagnosticId CreatePreviewOnDemand(
        string code, DiagnosticSeverity severity, params string[] systemTags)
    {
        List<string> tags = [DiagnosticTags.BuiltIn];
        if (DiagnosticTags.DisciplineForCode(code) is { } discipline) tags.Add(discipline);
        tags.AddRange(systemTags);

        return new(
            code,
            FragileFamilyParametersDiagnosticLocalizations.GetString($"{code}_description"),
            FragileFamilyParametersDiagnosticLocalizations.GetString($"{code}_message"),
            severity,
            true,
            false,
            string.Empty,
            systemTags: tags,
            isPreview: true,
            runsOnDemand: true);
    }
}
