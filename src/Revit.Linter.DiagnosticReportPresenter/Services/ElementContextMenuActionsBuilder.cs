using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;

namespace Revit.Linter.DiagnosticReportPresenter.Services;

/// <summary>Builds the unique entries of the fix and ignore submenus of the element context menu.</summary>
/// <remarks>
/// The caller supplies the check codes of the selected findings in menu order. A fix is unique by its
/// check code and title, so two checks that offer a fix with the same title keep separate entries; an
/// ignore entry is unique by its check code.
/// </remarks>
internal static class ElementContextMenuActionsBuilder
{
    public static IReadOnlyList<ElementContextMenuFix> BuildFixes(
        IEnumerable<string> diagnosticCodes,
        Func<string, IReadOnlyList<string>?> getFixTitles)
    {
        List<ElementContextMenuFix> fixes = [];
        foreach (string diagnosticCode in diagnosticCodes)
        {
            if (string.IsNullOrWhiteSpace(diagnosticCode)) continue;
            IReadOnlyList<string>? titles = getFixTitles(diagnosticCode);
            if (titles is null) continue;
            foreach (string title in titles)
            {
                if (string.IsNullOrWhiteSpace(title)) continue;
                if (ContainsFix(fixes, diagnosticCode, title)) continue;
                fixes.Add(new(diagnosticCode, title));
            }
        }
        return fixes;
    }

    public static IReadOnlyList<ElementContextMenuIgnore> BuildIgnores(IEnumerable<string> diagnosticCodes)
    {
        List<ElementContextMenuIgnore> ignores = [];
        foreach (string diagnosticCode in diagnosticCodes)
        {
            if (string.IsNullOrWhiteSpace(diagnosticCode)) continue;
            if (ContainsIgnore(ignores, diagnosticCode)) continue;
            ignores.Add(new(diagnosticCode, diagnosticCode));
        }
        return ignores;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "SonarAnalyzer",
        "S3267",
        Justification = "The loop avoids LINQ enumerator and closure allocations on every context menu open.")]
    private static bool ContainsFix(
        List<ElementContextMenuFix> fixes, string diagnosticCode, string title)
    {
        foreach (ElementContextMenuFix fix in fixes)
        {
            if (string.Equals(fix.DiagnosticCode, diagnosticCode, StringComparison.Ordinal)
                && string.Equals(fix.Title, title, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "SonarAnalyzer",
        "S3267",
        Justification = "The loop avoids LINQ enumerator and closure allocations on every context menu open.")]
    private static bool ContainsIgnore(
        List<ElementContextMenuIgnore> ignores, string diagnosticCode)
    {
        foreach (ElementContextMenuIgnore ignore in ignores)
            if (string.Equals(ignore.DiagnosticCode, diagnosticCode, StringComparison.Ordinal))
                return true;
        return false;
    }
}

