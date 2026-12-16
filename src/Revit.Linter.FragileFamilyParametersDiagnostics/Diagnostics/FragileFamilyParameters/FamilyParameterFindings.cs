namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

// One row per family type and parameter: every invalid range and point of that parameter is listed
// in its message, so a fragile parameter does not flood the report.
internal static class FamilyParameterFindings
{
    public static DiagnosticFeedback Create(
        FamilyType type,
        FamilyParameter parameter,
        IReadOnlyList<InvalidRegion> regions,
        Units units,
        ProbeDomain domain)
    {
        string separator = FragileFamilyParametersDiagnosticLocalizations.GetString("SHRD0043_listSeparator");
        List<string> parts = new(regions.Count);
        string error = string.Empty;
        foreach (InvalidRegion region in regions)
        {
            if (error.Length == 0) error = RegionFormatting.TrimError(region.Message);
            parts.Add(RegionFormatting.Format(region, units, domain));
        }

        return new DiagnosticFeedback(
            DiagnosticVerdict.NotValid,
            new Dictionary<string, object>
            {
                ["typeName"] = type.Name,
                ["parameterName"] = FamilyParameterText.ReadName(parameter),
                ["ranges"] = string.Join(separator, parts),
                ["error"] = error,
            });
    }

    // A type whose checked values repeat an earlier type reuses its probed regions: the row names
    // the type that shares the behaviour, not the type that was probed.
    public static void AddReused(
        List<DiagnosticFeedback> findings,
        IReadOnlyDictionary<ElementId, RegionSearch> results,
        FamilyType type,
        IReadOnlyList<FamilyParameter> parameters,
        Units units)
    {
        foreach (FamilyParameter parameter in parameters)
        {
            if (!results.TryGetValue(parameter.Id, out RegionSearch? result) || result is null) continue;
            if (result.Regions.Count == 0) continue;
            if (!ProbeDomain.TryCreate(parameter, out ProbeDomain? domain) || domain is null) continue;

            findings.Add(Create(type, parameter, result.Regions, units, domain));
        }
    }
}
