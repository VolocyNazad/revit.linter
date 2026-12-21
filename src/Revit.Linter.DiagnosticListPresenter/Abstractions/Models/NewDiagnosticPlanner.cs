namespace Revit.Linter.DiagnosticListPresenter.Abstractions.Models;

/// <summary>Compares the diagnostics of the running product with the ones the user has already seen.</summary>
/// <remarks>
/// The first run is the baseline: every diagnostic of that run is considered known, so a fresh installation
/// starts with the product defaults and no question. Later runs treat a code that is neither known nor
/// overridden by the user as new, and remember every current code so a diagnostic that was removed in one
/// version cannot come back as new.
/// </remarks>
public static class NewDiagnosticPlanner
{
    /// <summary>Builds the plan for one start.</summary>
    /// <param name="currentCodes">The built-in diagnostic codes of the running product.</param>
    /// <param name="knownCodes">The codes the user has already seen.</param>
    /// <param name="overriddenCodes">The codes the user has configured explicitly.</param>
    /// <param name="initialized">Whether the product has already recorded the codes of a previous start.</param>
    /// <returns>The new codes, the complete set to remember and whether this start is the baseline.</returns>
    public static NewDiagnosticPlan Create(
        IEnumerable<string> currentCodes,
        IEnumerable<string> knownCodes,
        IEnumerable<string> overriddenCodes,
        bool initialized)
    {
        if (currentCodes is null) throw new ArgumentNullException(nameof(currentCodes));

        string[] current = currentCodes
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToArray();
        if (!initialized) return new NewDiagnosticPlan([], current, IsFirstRun: true);

        HashSet<string> known = new(
            (knownCodes ?? []).Where(code => !string.IsNullOrWhiteSpace(code)),
            StringComparer.Ordinal);
        HashSet<string> overridden = new(
            (overriddenCodes ?? []).Where(code => !string.IsNullOrWhiteSpace(code)),
            StringComparer.Ordinal);

        string[] newCodes = current
            .Where(code => !known.Contains(code) && !overridden.Contains(code))
            .ToArray();
        foreach (string code in current) known.Add(code);

        return new NewDiagnosticPlan(
            newCodes,
            known.OrderBy(code => code, StringComparer.Ordinal).ToArray(),
            IsFirstRun: false);
    }
}