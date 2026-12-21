using Revit.Linter.DiagnosticListPresenter.Abstractions.Models;

namespace Revit.Linter.DiagnosticListPresenter.Tests;

public sealed class NewDiagnosticPlannerTests
{
    [Fact]
    public void First_run_keeps_every_current_code_and_offers_nothing()
    {
        NewDiagnosticPlan plan = NewDiagnosticPlanner.Create(
            ["SHRD003", "DOC001"],
            [],
            [],
            initialized: false);

        Assert.True(plan.IsFirstRun);
        Assert.Empty(plan.NewCodes);
        Assert.Equal(new[] { "DOC001", "SHRD003" }, plan.KnownCodes);
    }

    [Fact]
    public void A_code_the_user_has_never_seen_is_new()
    {
        NewDiagnosticPlan plan = NewDiagnosticPlanner.Create(
            ["SHRD003", "SHRD004"],
            ["SHRD003", "RETIRED001"],
            [],
            initialized: true);

        Assert.False(plan.IsFirstRun);
        Assert.Equal(new[] { "SHRD004" }, plan.NewCodes);
        Assert.Equal(new[] { "RETIRED001", "SHRD003", "SHRD004" }, plan.KnownCodes);
    }

    [Fact]
    public void A_code_the_user_has_configured_is_not_new()
    {
        NewDiagnosticPlan plan = NewDiagnosticPlanner.Create(
            ["SHRD003", "SHRD004"],
            ["SHRD003"],
            ["SHRD004"],
            initialized: true);

        Assert.Empty(plan.NewCodes);
        Assert.Equal(new[] { "SHRD003", "SHRD004" }, plan.KnownCodes);
    }

    [Fact]
    public void Blank_and_repeated_codes_do_not_produce_a_second_offer()
    {
        NewDiagnosticPlan plan = NewDiagnosticPlanner.Create(
            ["SHRD003", "SHRD003", "", "  "],
            ["SHRD003"],
            [],
            initialized: true);

        Assert.Empty(plan.NewCodes);
        Assert.Equal(new[] { "SHRD003" }, plan.KnownCodes);
    }

    [Fact]
    public void A_removed_code_stays_known_so_it_is_not_offered_again()
    {
        NewDiagnosticPlan plan = NewDiagnosticPlanner.Create(
            ["SHRD003"],
            ["SHRD003", "SHRD999"],
            [],
            initialized: true);

        Assert.Empty(plan.NewCodes);
        Assert.Equal(new[] { "SHRD003", "SHRD999" }, plan.KnownCodes);
    }
}
