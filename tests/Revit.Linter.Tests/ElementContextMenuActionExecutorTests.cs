using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;
using Revit.Linter.ElementContextMenu;

namespace Revit.Linter.Tests;

/// <summary>Covers how an element context menu command slot reaches the fix or ignore it showed.</summary>
public sealed class ElementContextMenuActionExecutorTests
{
    private static readonly ElementContextMenuActions Available = new(
        "Fix",
        [
            new ElementContextMenuFix("FIRST", "Pin level"),
            new ElementContextMenuFix("SECOND", "Delete array"),
        ],
        "Ignore",
        [
            new ElementContextMenuIgnore("SECOND", "SECOND"),
        ],
        []);

    [Fact]
    public void Fix_slot_applies_the_fix_with_the_index_and_scope_it_shows()
    {
        FakeActions actions = new();
        int slot = 1 * ElementContextMenuActionExecutor.ScopeCount
            + (int)ElementContextMenuScope.ActiveView;

        ElementContextMenuActionExecutor.ApplyFix(actions, Available, slot);

        Assert.Equal(
            new[] { ("SECOND", "Delete array", ElementContextMenuScope.ActiveView) },
            actions.AppliedFixes);
    }

    [Fact]
    public void Fix_slot_outside_the_fix_list_changes_nothing()
    {
        FakeActions actions = new();
        int slotAfterLast = 2 * ElementContextMenuActionExecutor.ScopeCount;

        ElementContextMenuActionExecutor.ApplyFix(actions, Available, -1);
        ElementContextMenuActionExecutor.ApplyFix(actions, Available, slotAfterLast);

        Assert.Empty(actions.AppliedFixes);
    }

    [Fact]
    public void Ignore_slot_applies_the_ignore_with_the_index_and_scope_it_shows()
    {
        FakeActions actions = new();

        ElementContextMenuActionExecutor.ApplyIgnore(
            actions, Available, (int)ElementContextMenuScope.Selected);

        Assert.Equal(
            new[] { ("SECOND", ElementContextMenuScope.Selected) },
            actions.AppliedIgnores);
    }

    [Fact]
    public void Ignore_slot_outside_the_ignore_list_changes_nothing()
    {
        FakeActions actions = new();

        ElementContextMenuActionExecutor.ApplyIgnore(actions, Available, -1);
        ElementContextMenuActionExecutor.ApplyIgnore(
            actions, Available, ElementContextMenuActionExecutor.ScopeCount);

        Assert.Empty(actions.AppliedIgnores);
    }

    private sealed class FakeActions : IElementContextMenuActions
    {
        public string MenuTitle => "Diagnostics";

        public List<(string DiagnosticCode, string FixTitle, ElementContextMenuScope Scope)> AppliedFixes { get; } = [];

        public List<(string DiagnosticCode, ElementContextMenuScope Scope)> AppliedIgnores { get; } = [];

        public ElementContextMenuActions GetActions() => Available;

        public void ApplyFix(
            string diagnosticCode, string fixTitle, ElementContextMenuScope scope) =>
            AppliedFixes.Add((diagnosticCode, fixTitle, scope));

        public void ApplyIgnore(string diagnosticCode, ElementContextMenuScope scope) =>
            AppliedIgnores.Add((diagnosticCode, scope));
    }
}

