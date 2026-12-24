using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class DiagnosticCheckSelectorTests
{
    private static readonly DiagnosticCheckCandidate[] Candidates =
    [
        new("DOC001", ["Project", "Shared"], IsEnabled: true, IsPreview: false),
        new("SHRD001", ["Parameters", "Shared"], IsEnabled: true, IsPreview: false),
        new("SHRD002", ["Shared"], IsEnabled: false, IsPreview: false),
        new("PREV001", ["Shared"], IsEnabled: true, IsPreview: true),
    ];

    [Fact]
    public void All_selects_every_enabled_check()
    {
        DiagnosticCheckSelection selection = DiagnosticCheckSelector.Create(["all"]).Select(Candidates, previewModeEnabled: false);

        Assert.Null(selection.IncludedCodes);
        Assert.Empty(selection.Warnings);
    }

    [Fact]
    public void Code_mask_and_tag_select_matching_enabled_checks()
    {
        DiagnosticCheckSelection selection =
            DiagnosticCheckSelector.Create(["shrd*", "#parameters"]).Select(Candidates, previewModeEnabled: false);

        Assert.Equal(["SHRD001"], selection.IncludedCodes);
    }

    [Fact]
    public void Disabled_and_unknown_selections_produce_warnings()
    {
        DiagnosticCheckSelection selection =
            DiagnosticCheckSelector.Create(["SHRD002", "NOPE"]).Select(Candidates, previewModeEnabled: false);

        Assert.Empty(selection.IncludedCodes!);
        Assert.Contains(selection.Warnings, warning => warning.Contains("SHRD002") && warning.Contains("disabled"));
        Assert.Contains(selection.Warnings, warning => warning.Contains("NOPE"));
    }

    [Fact]
    public void Question_mask_tag_case_and_all_with_other_entries_are_supported()
    {
        DiagnosticCheckSelection mask =
            DiagnosticCheckSelector.Create(["SHRD00?"]).Select(Candidates, previewModeEnabled: false);
        DiagnosticCheckSelection tag =
            DiagnosticCheckSelector.Create(["#PARAMETERS"]).Select(Candidates, previewModeEnabled: false);
        DiagnosticCheckSelection allWithEntry =
            DiagnosticCheckSelector.Create(["DOC001", "all"]).Select(Candidates, previewModeEnabled: false);
        DiagnosticCheckSelection empty =
            DiagnosticCheckSelector.Create([]).Select(Candidates, previewModeEnabled: false);

        Assert.Equal(["SHRD001"], mask.IncludedCodes);
        Assert.Equal(["SHRD001"], tag.IncludedCodes);
        Assert.Null(allWithEntry.IncludedCodes);
        Assert.Null(empty.IncludedCodes);
    }

    [Fact]
    public void Duplicate_disabled_selection_reports_one_warning()
    {
        DiagnosticCheckSelection selection =
            DiagnosticCheckSelector.Create(["SHRD002", "shrd002"]).Select(Candidates, previewModeEnabled: false);

        Assert.Single(selection.Warnings);
    }

    [Fact]
    public void Preview_check_runs_only_when_preview_mode_is_on()
    {
        DiagnosticCheckSelection off =
            DiagnosticCheckSelector.Create(["PREV001"]).Select(Candidates, previewModeEnabled: false);
        DiagnosticCheckSelection on =
            DiagnosticCheckSelector.Create(["PREV001"]).Select(Candidates, previewModeEnabled: true);

        Assert.Empty(off.IncludedCodes!);
        Assert.Contains(off.Warnings, warning => warning.Contains("preview mode"));
        Assert.Equal(["PREV001"], on.IncludedCodes);
    }
}
