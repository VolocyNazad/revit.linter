namespace Revit.Linter.DiagnosticListPresenter.Abstractions.Models;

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