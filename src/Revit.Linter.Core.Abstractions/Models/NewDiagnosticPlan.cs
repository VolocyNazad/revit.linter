namespace Revit.Linter.Core.Abstractions.Models;

/// <summary>Describes which diagnostics a user has seen and which of them are still new.</summary>
/// <param name="NewCodes">The diagnostics that appeared after the user's last start and need an offer.</param>
/// <param name="KnownCodes">The complete set to remember as seen.</param>
/// <param name="IsFirstRun">Whether the product had no record of the user's diagnostics yet.</param>
public sealed record NewDiagnosticPlan(
    IReadOnlyList<string> NewCodes,
    IReadOnlyList<string> KnownCodes,
    bool IsFirstRun);

/// <summary>Describes what one start does with the built-in diagnostics and what it offers.</summary>
/// <param name="IsFirstRun">Whether the product has no record of the user's diagnostics yet.</param>
/// <param name="CodesToDisable">The new codes written off before the panes read the catalog.</param>
/// <param name="PendingCodes">The codes offered now and not yet answered.</param>
/// <param name="KnownCodes">The complete set to remember as seen.</param>
/// <param name="ShowOffer">Whether the pane shows the inline alert.</param>
public sealed record NewDiagnosticOfferDecision(
    bool IsFirstRun,
    IReadOnlyList<string> CodesToDisable,
    IReadOnlyList<string> PendingCodes,
    IReadOnlyList<string> KnownCodes,
    bool ShowOffer);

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

/// <summary>Combines the seen codes with the codes still offered by an earlier start.</summary>
/// <remarks>
/// A code that is no longer in the catalog stops being offered, so a removed diagnostic cannot keep an alert
/// alive. A code that was already offered is not disabled again; the start only shows the offer that is still
/// waiting for an answer.
/// </remarks>
public static class NewDiagnosticOfferPlanner
{
    /// <summary>Builds the offer decision for one start.</summary>
    /// <param name="currentCodes">The built-in diagnostic codes of the running product.</param>
    /// <param name="knownCodes">The codes the user has already seen.</param>
    /// <param name="pendingCodes">The codes offered by an earlier start and not yet answered.</param>
    /// <param name="overriddenCodes">The codes the user has configured explicitly.</param>
    /// <param name="initialized">Whether the product has already recorded the codes of a previous start.</param>
    /// <returns>The codes to disable, the codes to keep in the offer and whether to show the alert.</returns>
    public static NewDiagnosticOfferDecision Create(
        IEnumerable<string> currentCodes,
        IEnumerable<string> knownCodes,
        IEnumerable<string> pendingCodes,
        IEnumerable<string> overriddenCodes,
        bool initialized)
    {
        if (currentCodes is null) throw new ArgumentNullException(nameof(currentCodes));

        string[] current = Normalize(currentCodes);
        NewDiagnosticPlan plan = NewDiagnosticPlanner.Create(current, knownCodes, overriddenCodes, initialized);
        if (plan.IsFirstRun)
            return new NewDiagnosticOfferDecision(true, [], [], plan.KnownCodes, ShowOffer: false);

        HashSet<string> currentSet = new(current, StringComparer.Ordinal);
        string[] pending = Normalize(pendingCodes).Where(currentSet.Contains).ToArray();
        string[] toDisable = plan.NewCodes
            .Where(code => !pending.Contains(code, StringComparer.Ordinal))
            .ToArray();
        string[] pendingAfter = Normalize(pending.Concat(toDisable));

        return new NewDiagnosticOfferDecision(
            false,
            toDisable,
            pendingAfter,
            plan.KnownCodes,
            ShowOffer: pendingAfter.Length > 0);
    }

    private static string[] Normalize(IEnumerable<string> codes) =>
        (codes ?? Array.Empty<string>())
        .Where(code => !string.IsNullOrWhiteSpace(code))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(code => code, StringComparer.Ordinal)
        .ToArray();
}

