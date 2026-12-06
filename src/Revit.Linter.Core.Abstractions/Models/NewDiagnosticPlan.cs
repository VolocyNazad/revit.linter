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
/// <param name="PreviewCodesToDisable">The new preview codes written off while the preview mode is off.</param>
/// <param name="PendingPreviewCodes">The preview codes offered to enable the mode and not yet answered.</param>
/// <param name="NewPreviewCodes">The new preview codes that run because the preview mode is on.</param>
/// <param name="KnownCodes">The complete set to remember as seen.</param>
/// <param name="ShowOffer">Whether the pane shows the offer of the new diagnostics.</param>
/// <param name="ShowPreviewOffer">Whether the pane offers to enable the preview mode.</param>
/// <param name="ShowPreviewWarning">Whether the pane warns that new preview checks run.</param>
/// <param name="PromotedPreviewCodes">The preview codes that became regular and are offered because they are off.</param>
/// <param name="PreviewIntroducedCodes">The preview codes introduced as preview and still in preview.</param>
public sealed record NewDiagnosticOfferDecision(
    bool IsFirstRun,
    IReadOnlyList<string> CodesToDisable,
    IReadOnlyList<string> PendingCodes,
    IReadOnlyList<string> PreviewCodesToDisable,
    IReadOnlyList<string> PendingPreviewCodes,
    IReadOnlyList<string> NewPreviewCodes,
    IReadOnlyList<string> KnownCodes,
    bool ShowOffer,
    bool ShowPreviewOffer,
    bool ShowPreviewWarning,
    IReadOnlyList<string> PromotedPreviewCodes,
    IReadOnlyList<string> PreviewIntroducedCodes);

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
    /// <param name="previewCodes">The codes of the built-in diagnostics marked as preview.</param>
    /// <param name="offCodes">The current codes that are not running, either off or hidden.</param>
    /// <param name="knownCodes">The codes the user has already seen.</param>
    /// <param name="pendingCodes">The codes offered by an earlier start and not yet answered.</param>
    /// <param name="pendingPreviewCodes">The preview codes offered to enable the mode and not yet answered.</param>
    /// <param name="introducedPreviewCodes">The preview codes that appeared as preview and may become regular.</param>
    /// <param name="overriddenCodes">The codes the user has configured explicitly.</param>
    /// <param name="initialized">Whether the product has already recorded the codes of a previous start.</param>
    /// <param name="previewEnabled">Whether the user opted into the preview checks.</param>
    /// <returns>The codes to disable, the codes to keep in each offer and whether to show the alerts.</returns>
    public static NewDiagnosticOfferDecision Create(
        IEnumerable<string> currentCodes,
        IEnumerable<string> previewCodes,
        IEnumerable<string> offCodes,
        IEnumerable<string> knownCodes,
        IEnumerable<string> pendingCodes,
        IEnumerable<string> pendingPreviewCodes,
        IEnumerable<string> introducedPreviewCodes,
        IEnumerable<string> overriddenCodes,
        bool initialized,
        bool previewEnabled)
    {
        if (currentCodes is null) throw new ArgumentNullException(nameof(currentCodes));

        string[] current = Normalize(currentCodes);
        NewDiagnosticPlan plan = NewDiagnosticPlanner.Create(current, knownCodes, overriddenCodes, initialized);
        if (plan.IsFirstRun)
            return new NewDiagnosticOfferDecision(
                true, [], [], [], [], [], plan.KnownCodes, false, false, false, [], []);

        HashSet<string> previewSet = new(Normalize(previewCodes), StringComparer.Ordinal);
        HashSet<string> currentSet = new(current, StringComparer.Ordinal);
        HashSet<string> offSet = new(Normalize(offCodes), StringComparer.Ordinal);
        HashSet<string> normalCurrent = new(
            current.Where(code => !previewSet.Contains(code)), StringComparer.Ordinal);
        HashSet<string> overridden = new(Normalize(overriddenCodes), StringComparer.Ordinal);
        HashSet<string> known = new(Normalize(knownCodes), StringComparer.Ordinal);

        // The normal offer keeps its own pending list, so a preview decision never answers a normal check.
        string[] pending = Normalize(pendingCodes).Where(normalCurrent.Contains).ToArray();
        string[] newNormal = Normalize(normalCurrent
            .Where(code => !known.Contains(code) && !overridden.Contains(code)
                           && !pending.Contains(code, StringComparer.Ordinal)));

        string[] previewCurrent = Normalize(previewSet.Where(currentSet.Contains));
        string[] pendingPreview = Normalize(pendingPreviewCodes).Where(previewSet.Contains).ToArray();
        string[] newPreview = Normalize(previewCurrent
            .Where(code => !known.Contains(code) && !overridden.Contains(code)
                           && !pendingPreview.Contains(code, StringComparer.Ordinal)));

        // A check that appeared as preview and is regular now is offered like a new check when it is off:
        // the preview offer asked about the mode, not about this check, and the user may never have seen it.
        string[] introducedPreview = Normalize(introducedPreviewCodes);
        string[] promoted = Normalize(introducedPreview
            .Where(code => currentSet.Contains(code) && !previewSet.Contains(code)));
        string[] promotedToOffer = Normalize(promoted.Where(offSet.Contains));
        string[] pendingAfter = Normalize(pending.Concat(newNormal).Concat(promotedToOffer));

        string[] previewToDisable = [];
        string[] pendingPreviewAfter = [];
        string[] newPreviewForWarning = [];
        bool showPreviewOffer = false;
        if (previewEnabled)
        {
            // The user opted into previews, so a new preview check runs like any other check.
            newPreviewForWarning = newPreview;
        }
        else
        {
            previewToDisable = newPreview;
            pendingPreviewAfter = Normalize(pendingPreview.Concat(newPreview));
            showPreviewOffer = pendingPreviewAfter.Length > 0;
        }

        // Remember the checks introduced as preview while they are still preview; a regular one is done.
        string[] introducedPreviewAfter = Normalize(
            introducedPreview.Where(previewSet.Contains).Concat(newPreview));

        HashSet<string> knownAfter = new(known, StringComparer.Ordinal);
        foreach (string code in current) knownAfter.Add(code);

        return new NewDiagnosticOfferDecision(
            false,
            newNormal,
            pendingAfter,
            previewToDisable,
            pendingPreviewAfter,
            newPreviewForWarning,
            knownAfter.OrderBy(code => code, StringComparer.Ordinal).ToArray(),
            ShowOffer: pendingAfter.Length > 0,
            ShowPreviewOffer: showPreviewOffer,
            ShowPreviewWarning: newPreviewForWarning.Length > 0,
            promotedToOffer,
            introducedPreviewAfter);
    }

    private static string[] Normalize(IEnumerable<string> codes) =>
        (codes ?? Array.Empty<string>())
        .Where(code => !string.IsNullOrWhiteSpace(code))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(code => code, StringComparer.Ordinal)
        .ToArray();
}

