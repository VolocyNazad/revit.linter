using Revit.Linter.DiagnosticListPresenter.Abstractions.Models;

namespace Revit.Linter.DiagnosticListPresenter.Tests;

public sealed class NewDiagnosticOfferPlannerTests
{
    [Fact]
    public void First_run_disables_nothing_and_shows_no_offer()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "DOC001"],
            initialized: false);

        Assert.True(decision.IsFirstRun);
        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.Empty(decision.PreviewCodesToDisable);
        Assert.Empty(decision.PendingPreviewCodes);
        Assert.Empty(decision.NewPreviewCodes);
        Assert.Empty(decision.PromotedPreviewCodes);
        Assert.Empty(decision.PreviewIntroducedCodes);
        Assert.False(decision.ShowOffer);
        Assert.False(decision.ShowPreviewOffer);
        Assert.False(decision.ShowPreviewWarning);
        Assert.Equal(new[] { "DOC001", "SHRD003" }, decision.KnownCodes);
    }

    [Fact]
    public void An_empty_first_run_does_not_become_a_baseline()
    {
        NewDiagnosticOfferDecision decision = Plan([], initialized: false);

        Assert.True(decision.IsFirstRun);
        Assert.Empty(decision.KnownCodes);
        Assert.False(decision.ShowOffer);
    }

    [Fact]
    public void A_new_code_is_disabled_and_offered()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            known: ["SHRD003"]);

        Assert.False(decision.IsFirstRun);
        Assert.Equal(new[] { "SHRD004" }, decision.CodesToDisable);
        Assert.Equal(new[] { "SHRD004" }, decision.PendingCodes);
        Assert.True(decision.ShowOffer);
        Assert.Equal(new[] { "SHRD003", "SHRD004" }, decision.KnownCodes);
    }

    [Fact]
    public void A_code_offered_by_an_earlier_start_is_not_disabled_again()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            known: ["SHRD003", "SHRD004"],
            pending: ["SHRD004"]);

        Assert.Empty(decision.CodesToDisable);
        Assert.Equal(new[] { "SHRD004" }, decision.PendingCodes);
        Assert.True(decision.ShowOffer);
    }

    [Fact]
    public void A_code_the_user_configured_is_not_offered()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            known: ["SHRD003"],
            overridden: ["SHRD004"]);

        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.False(decision.ShowOffer);
        Assert.Equal(new[] { "SHRD003", "SHRD004" }, decision.KnownCodes);
    }

    [Fact]
    public void A_pending_code_that_left_the_catalog_stops_the_offer()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003"],
            known: ["SHRD003", "SHRD999"],
            pending: ["SHRD999"]);

        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.False(decision.ShowOffer);
    }

    [Fact]
    public void A_dismissed_offer_is_not_shown_again()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            known: ["SHRD003", "SHRD004"]);

        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.False(decision.ShowOffer);
    }

    [Fact]
    public void A_new_preview_code_is_disabled_and_offered_with_the_mode_off()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            preview: ["SHRD004"],
            known: ["SHRD003"]);

        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.Equal(new[] { "SHRD004" }, decision.PreviewCodesToDisable);
        Assert.Equal(new[] { "SHRD004" }, decision.PendingPreviewCodes);
        Assert.Empty(decision.NewPreviewCodes);
        Assert.False(decision.ShowOffer);
        Assert.True(decision.ShowPreviewOffer);
        Assert.False(decision.ShowPreviewWarning);
        Assert.Equal(new[] { "SHRD004" }, decision.PreviewIntroducedCodes);
    }

    [Fact]
    public void A_new_preview_code_runs_when_the_mode_is_on_and_only_warns()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            preview: ["SHRD004"],
            known: ["SHRD003"],
            previewEnabled: true);

        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.Empty(decision.PreviewCodesToDisable);
        Assert.Empty(decision.PendingPreviewCodes);
        Assert.Equal(new[] { "SHRD004" }, decision.NewPreviewCodes);
        Assert.False(decision.ShowOffer);
        Assert.False(decision.ShowPreviewOffer);
        Assert.True(decision.ShowPreviewWarning);
        Assert.Equal(new[] { "SHRD004" }, decision.PreviewIntroducedCodes);
    }

    [Fact]
    public void A_preview_offer_waiting_for_an_answer_is_not_disabled_again()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            preview: ["SHRD004"],
            known: ["SHRD003", "SHRD004"],
            pendingPreview: ["SHRD004"],
            introduced: ["SHRD004"]);

        Assert.Empty(decision.PreviewCodesToDisable);
        Assert.Equal(new[] { "SHRD004" }, decision.PendingPreviewCodes);
        Assert.True(decision.ShowPreviewOffer);
        Assert.Equal(new[] { "SHRD004" }, decision.PreviewIntroducedCodes);
    }

    [Fact]
    public void A_preview_code_the_user_configured_is_not_offered()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            preview: ["SHRD004"],
            known: ["SHRD003"],
            overridden: ["SHRD004"]);

        Assert.Empty(decision.PreviewCodesToDisable);
        Assert.Empty(decision.PendingPreviewCodes);
        Assert.False(decision.ShowPreviewOffer);
        Assert.False(decision.ShowPreviewWarning);
        Assert.Empty(decision.PreviewIntroducedCodes);
    }

    [Fact]
    public void A_normal_offer_does_not_touch_the_preview_offer()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004", "SHRD005"],
            preview: ["SHRD004"],
            known: ["SHRD003"]);

        Assert.Equal(new[] { "SHRD005" }, decision.CodesToDisable);
        Assert.Equal(new[] { "SHRD005" }, decision.PendingCodes);
        Assert.Equal(new[] { "SHRD004" }, decision.PreviewCodesToDisable);
        Assert.Equal(new[] { "SHRD004" }, decision.PendingPreviewCodes);
        Assert.True(decision.ShowOffer);
        Assert.True(decision.ShowPreviewOffer);
    }

    [Fact]
    public void A_preview_check_that_left_preview_while_off_is_offered()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            off: ["SHRD004"],
            known: ["SHRD003", "SHRD004"],
            introduced: ["SHRD004"]);

        Assert.Equal(new[] { "SHRD004" }, decision.PromotedPreviewCodes);
        Assert.Equal(new[] { "SHRD004" }, decision.PendingCodes);
        Assert.True(decision.ShowOffer);
        Assert.Empty(decision.PreviewCodesToDisable);
        Assert.Empty(decision.PendingPreviewCodes);
        Assert.False(decision.ShowPreviewOffer);
        Assert.Empty(decision.PreviewIntroducedCodes);
    }

    [Fact]
    public void A_preview_check_that_left_preview_while_on_is_not_offered()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003", "SHRD004"],
            known: ["SHRD003", "SHRD004"],
            introduced: ["SHRD004"]);

        Assert.Empty(decision.PromotedPreviewCodes);
        Assert.Empty(decision.PendingCodes);
        Assert.False(decision.ShowOffer);
        Assert.Empty(decision.PreviewIntroducedCodes);
    }

    [Fact]
    public void A_preview_check_removed_from_the_catalog_is_forgotten()
    {
        NewDiagnosticOfferDecision decision = Plan(
            ["SHRD003"],
            known: ["SHRD003", "SHRD004"],
            introduced: ["SHRD004"]);

        Assert.Empty(decision.PromotedPreviewCodes);
        Assert.Empty(decision.PendingCodes);
        Assert.Empty(decision.PreviewIntroducedCodes);
        Assert.False(decision.ShowOffer);
    }

    private static NewDiagnosticOfferDecision Plan(
        string[] current,
        string[]? preview = null,
        string[]? off = null,
        string[]? known = null,
        string[]? pending = null,
        string[]? pendingPreview = null,
        string[]? introduced = null,
        string[]? overridden = null,
        bool initialized = true,
        bool previewEnabled = false) =>
        NewDiagnosticOfferPlanner.Create(
            current,
            preview ?? [],
            off ?? [],
            known ?? [],
            pending ?? [],
            pendingPreview ?? [],
            introduced ?? [],
            overridden ?? [],
            initialized,
            previewEnabled);
}
