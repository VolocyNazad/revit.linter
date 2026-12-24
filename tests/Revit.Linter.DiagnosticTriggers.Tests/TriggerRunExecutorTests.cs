using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerRunExecutorTests
{
    private static readonly DiagnosticCheckCandidate[] Candidates =
    [
        new("DOC001", ["Project"], IsEnabled: true, IsPreview: false),
        new("SHRD001", ["Shared"], IsEnabled: true, IsPreview: false),
        new("SHRD002", ["Shared"], IsEnabled: false, IsPreview: false),
        new("PREV001", ["Shared"], IsEnabled: true, IsPreview: true),
    ];

    [Fact]
    public void Selected_check_count_excludes_preview_checks_when_preview_mode_is_off()
    {
        DiagnosticCheckSelection selection = DiagnosticCheckSelector.Create(["all"]).Select(Candidates, previewModeEnabled: false);

        int count = TriggerRunExecutor.CountSelectedChecks(selection, Candidates, previewModeEnabled: false);

        Assert.Null(selection.IncludedCodes);
        Assert.Equal(2, count);
    }

    [Fact]
    public void Selected_check_count_includes_preview_checks_when_preview_mode_is_on()
    {
        DiagnosticCheckSelection selection = DiagnosticCheckSelector.Create(["all"]).Select(Candidates, previewModeEnabled: true);

        int count = TriggerRunExecutor.CountSelectedChecks(selection, Candidates, previewModeEnabled: true);

        Assert.Null(selection.IncludedCodes);
        Assert.Equal(3, count);
    }

    [Fact]
    public void Selected_check_count_uses_the_included_codes_of_an_explicit_selection()
    {
        DiagnosticCheckSelection selection = DiagnosticCheckSelector.Create(["doc*", "PREV001"]).Select(Candidates, previewModeEnabled: false);

        int count = TriggerRunExecutor.CountSelectedChecks(selection, Candidates, previewModeEnabled: false);

        Assert.Equal(["DOC001"], selection.IncludedCodes);
        Assert.Equal(1, count);
    }
}
