using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.Core.Tests;

public sealed class NewDiagnosticOfferPlannerTests
{
    [Fact]
    public void First_run_disables_nothing_and_shows_no_offer()
    {
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            ["SHRD003", "DOC001"],
            [],
            [],
            [],
            initialized: false);

        Assert.True(decision.IsFirstRun);
        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.False(decision.ShowOffer);
        Assert.Equal(new[] { "DOC001", "SHRD003" }, decision.KnownCodes);
    }

    [Fact]
    public void An_empty_first_run_does_not_become_a_baseline()
    {
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            [],
            [],
            [],
            [],
            initialized: false);

        Assert.True(decision.IsFirstRun);
        Assert.Empty(decision.KnownCodes);
        Assert.False(decision.ShowOffer);
    }

    [Fact]
    public void A_new_code_is_disabled_and_offered()
    {
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            ["SHRD003", "SHRD004"],
            ["SHRD003"],
            [],
            [],
            initialized: true);

        Assert.False(decision.IsFirstRun);
        Assert.Equal(new[] { "SHRD004" }, decision.CodesToDisable);
        Assert.Equal(new[] { "SHRD004" }, decision.PendingCodes);
        Assert.True(decision.ShowOffer);
        Assert.Equal(new[] { "SHRD003", "SHRD004" }, decision.KnownCodes);
    }

    [Fact]
    public void A_code_offered_by_an_earlier_start_is_not_disabled_again()
    {
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            ["SHRD003", "SHRD004"],
            ["SHRD003", "SHRD004"],
            ["SHRD004"],
            [],
            initialized: true);

        Assert.Empty(decision.CodesToDisable);
        Assert.Equal(new[] { "SHRD004" }, decision.PendingCodes);
        Assert.True(decision.ShowOffer);
    }

    [Fact]
    public void A_code_the_user_configured_is_not_offered()
    {
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            ["SHRD003", "SHRD004"],
            ["SHRD003"],
            [],
            ["SHRD004"],
            initialized: true);

        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.False(decision.ShowOffer);
        Assert.Equal(new[] { "SHRD003", "SHRD004" }, decision.KnownCodes);
    }

    [Fact]
    public void A_pending_code_that_left_the_catalog_stops_the_offer()
    {
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            ["SHRD003"],
            ["SHRD003", "SHRD999"],
            ["SHRD999"],
            [],
            initialized: true);

        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.False(decision.ShowOffer);
    }

    [Fact]
    public void A_dismissed_offer_is_not_shown_again()
    {
        NewDiagnosticOfferDecision decision = NewDiagnosticOfferPlanner.Create(
            ["SHRD003", "SHRD004"],
            ["SHRD003", "SHRD004"],
            [],
            [],
            initialized: true);

        Assert.Empty(decision.CodesToDisable);
        Assert.Empty(decision.PendingCodes);
        Assert.False(decision.ShowOffer);
    }
}
