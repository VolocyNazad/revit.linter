using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.DiagnosticReportPresenter.Services;

namespace Revit.Linter.DiagnosticReportPresenter.Tests;

/// <summary>Covers the unique fix and ignore entries the element context menu builds for selected findings.</summary>
public sealed class ElementContextMenuActionsBuilderTests
{
    private static IReadOnlyList<string>? FindTitles(Dictionary<string, IReadOnlyList<string>> titles, string code) =>
        titles.TryGetValue(code, out IReadOnlyList<string>? value) ? value : null;

    [Fact]
    public void BuildFixes_keeps_the_fix_order_of_each_check_and_removes_duplicates()
    {
        Dictionary<string, IReadOnlyList<string>> titles = new()
        {
            ["FIRST"] = ["Delete array", "Unbind array", "Delete array"],
            ["SECOND"] = ["Pin level"],
        };

        IReadOnlyList<ElementContextMenuFix> fixes = ElementContextMenuActionsBuilder.BuildFixes(
            ["FIRST", "SECOND", "FIRST"],
            code => FindTitles(titles, code));

        Assert.Equal(
            [
                new ElementContextMenuFix("FIRST", "Delete array"),
                new ElementContextMenuFix("FIRST", "Unbind array"),
                new ElementContextMenuFix("SECOND", "Pin level"),
            ],
            fixes);
    }

    [Fact]
    public void BuildFixes_keeps_fixes_with_the_same_title_from_different_checks()
    {
        Dictionary<string, IReadOnlyList<string>> titles = new()
        {
            ["FIRST"] = ["Delete unused element"],
            ["SECOND"] = ["Delete unused element"],
        };

        IReadOnlyList<ElementContextMenuFix> fixes = ElementContextMenuActionsBuilder.BuildFixes(
            ["FIRST", "SECOND"],
            code => FindTitles(titles, code));

        Assert.Equal(
            [
                new ElementContextMenuFix("FIRST", "Delete unused element"),
                new ElementContextMenuFix("SECOND", "Delete unused element"),
            ],
            fixes);
    }

    [Fact]
    public void BuildFixes_skips_blank_codes_titles_and_checks_without_fixes()
    {
        Dictionary<string, IReadOnlyList<string>> titles = new()
        {
            ["FIRST"] = [" ", "Pin level"],
            ["SECOND"] = [],
        };

        IReadOnlyList<ElementContextMenuFix> fixes = ElementContextMenuActionsBuilder.BuildFixes(
            ["", "  ", "FIRST", "SECOND", "UNKNOWN"],
            code => FindTitles(titles, code));

        Assert.Equal([new ElementContextMenuFix("FIRST", "Pin level")], fixes);
    }

    [Fact]
    public void BuildIgnores_adds_one_entry_per_check_in_menu_order()
    {
        IReadOnlyList<ElementContextMenuIgnore> ignores =
            ElementContextMenuActionsBuilder.BuildIgnores(["SECOND", "", "FIRST", "SECOND", "  "]);

        Assert.Equal(
            [
                new ElementContextMenuIgnore("SECOND", "SECOND"),
                new ElementContextMenuIgnore("FIRST", "FIRST"),
            ],
            ignores);
    }

    [Fact]
    public void Empty_action_list_is_reported_as_empty()
    {
        ElementContextMenuActions actions = new(
            "Fix",
            [],
            "Ignore",
            [],
            []);

        Assert.True(actions.IsEmpty);
    }

    [Fact]
    public void Action_list_with_one_entry_is_not_empty()
    {
        ElementContextMenuActions actions = new(
            "Fix",
            [new ElementContextMenuFix("FIRST", "Pin level")],
            "Ignore",
            [],
            []);

        Assert.False(actions.IsEmpty);
    }
}


