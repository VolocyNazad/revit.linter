// The fixes and ignores the Revit context menu offers for the selected elements.

using Autodesk.Revit.UI;
using Microsoft.Extensions.Logging;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;
using Revit.Linter.DiagnosticReportPresenter.Services;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class DiagnosticReportViewModel : IElementContextMenuActions
{
    private static readonly ElementContextMenuActions EmptyContextMenuActions = new(
        string.Empty, [], string.Empty, [], []);
    private readonly Dictionary<string, IReadOnlyList<string>> _elementFixTitlesByCode =
        new(StringComparer.Ordinal);

    string IElementContextMenuActions.MenuTitle => GetLocalizedString("elementContextMenu_menuTitle");

    ElementContextMenuActions IElementContextMenuActions.GetActions() => GetElementContextMenuActions();

    void IElementContextMenuActions.ApplyFix(
        string diagnosticCode, string fixTitle, ElementContextMenuScope scope) =>
        ApplyElementFix(diagnosticCode, fixTitle, scope);

    void IElementContextMenuActions.ApplyIgnore(
        string diagnosticCode, ElementContextMenuScope scope) =>
        ApplyElementIgnore(diagnosticCode, scope);

    private ElementContextMenuActions GetElementContextMenuActions()
    {
        try
        {
            UIDocument? uiDocument = _revitContext.ActiveUIDocument;
            Document? document = uiDocument?.Document;
            if (uiDocument is null || document is null || !document.IsValidObject) return EmptyContextMenuActions;

            ICollection<ElementId> selectedIds = uiDocument.Selection.GetElementIds();
            if (selectedIds.Count == 0) return EmptyContextMenuActions;

            IReadOnlyList<string> diagnosticCodes = GetSelectedDiagnosticCodes(document, selectedIds);
            if (diagnosticCodes.Count == 0) return EmptyContextMenuActions;

            IReadOnlyList<ElementContextMenuFix> fixes =
                ElementContextMenuActionsBuilder.BuildFixes(diagnosticCodes, GetElementFixTitles);
            IReadOnlyList<ElementContextMenuIgnore> ignores =
                ElementContextMenuActionsBuilder.BuildIgnores(diagnosticCodes);
            return new(
                GetLocalizedString("elementContextMenu_fixTitle"),
                fixes,
                GetLocalizedString("elementContextMenu_ignoreTitle"),
                ignores,
                [
                    new(ElementContextMenuScope.All, GetLocalizedString("elementContextMenu_scopeAll_text")),
                    new(ElementContextMenuScope.ActiveView, GetLocalizedString("elementContextMenu_scopeActiveView_text")),
                    new(ElementContextMenuScope.Selected, GetLocalizedString("elementContextMenu_scopeSelected_text")),
                ]);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed to collect the element context menu actions");
            return EmptyContextMenuActions;
        }
    }

    private IReadOnlyList<string> GetSelectedDiagnosticCodes(
        Document document, ICollection<ElementId> selectedIds)
    {
        string documentTitle = document.Title;
        HashSet<ElementId> ids = [.. selectedIds];
        List<string> codes = [];
        foreach (DiagnosticReportItemViewModel row in Collection)
        {
            if (!IsSelectedElementRow(row, documentTitle, ids)) continue;
            string code = row.Code;
            if (string.IsNullOrWhiteSpace(code)) continue;

            int index = codes.BinarySearch(code, StringComparer.Ordinal);
            if (index < 0) codes.Insert(~index, code);
        }
        return codes;
    }

    private static bool IsSelectedElementRow(
        DiagnosticReportItemViewModel row, string documentTitle, HashSet<ElementId> selectedIds) =>
        row.Target is Element
        && string.Equals(row.DocumentTitle, documentTitle, StringComparison.Ordinal)
        && row.TargetElementId is { } targetId
        && selectedIds.Contains(targetId);

    private IReadOnlyList<string>? GetElementFixTitles(string diagnosticCode)
    {
        if (_elementFixTitlesByCode.TryGetValue(diagnosticCode, out IReadOnlyList<string>? cached))
            return cached;
        if (!_elementRegistrationsByCode.TryGetValue(diagnosticCode, out ElementDiagnosticRegistration? registration))
            return null;

        List<string> titles = new(registration.Fixes.Count);
        foreach (IElementFix fix in registration.Fixes)
            titles.Add(fix.Value);
        _elementFixTitlesByCode[diagnosticCode] = titles;
        return titles;
    }

    private List<DiagnosticReportItemViewModel> ResolveContextMenuRows(
        Document document, string diagnosticCode, ElementContextMenuScope scope)
    {
        if (document is not { IsValidObject: true }) return [];

        HashSet<ElementId>? acceptedIds = scope switch
        {
            ElementContextMenuScope.Selected => GetSelectedElementIds(),
            ElementContextMenuScope.ActiveView => GetActiveViewElementIds(document),
            ElementContextMenuScope.All => null,
            _ => [],
        };
        if (scope is not ElementContextMenuScope.All && acceptedIds is not { Count: > 0 }) return [];

        string documentTitle = document.Title;
        List<DiagnosticReportItemViewModel> rows = [];
        foreach (DiagnosticReportItemViewModel row in Collection)
        {
            if (!string.Equals(row.Code, diagnosticCode, StringComparison.Ordinal)) continue;
            if (row.Target is not Element) continue;
            if (!string.Equals(row.DocumentTitle, documentTitle, StringComparison.Ordinal)) continue;
            if (acceptedIds is not null
                && (row.TargetElementId is not { } targetId || !acceptedIds.Contains(targetId)))
            {
                continue;
            }
            rows.Add(row);
        }
        return rows;
    }

    private HashSet<ElementId> GetSelectedElementIds()
    {
        UIDocument? uiDocument = _revitContext.ActiveUIDocument;
        return uiDocument is null ? [] : [.. uiDocument.Selection.GetElementIds()];
    }

    private static HashSet<ElementId> GetActiveViewElementIds(Document document)
    {
        View? activeView = document.ActiveView;
        if (activeView is null) return [];

        HashSet<ElementId> elementIds = [activeView.Id];
        elementIds.UnionWith(
            new FilteredElementCollector(document, activeView.Id)
                .WhereElementIsNotElementType()
                .ToElementIds());
        return elementIds;
    }

    private void ApplyElementFix(
        string diagnosticCode, string fixTitle, ElementContextMenuScope scope)
    {
        if (string.IsNullOrWhiteSpace(diagnosticCode) || string.IsNullOrWhiteSpace(fixTitle)) return;
        try
        {
            if (!TryGetActiveDocument(out Document? document)) return;
            if (!_elementRegistrationsByCode.TryGetValue(diagnosticCode, out ElementDiagnosticRegistration? registration))
            {
                _logger.LogWarning(
                    "The context menu fix {FixTitle} is unavailable: diagnostic {DiagnosticCode} is not registered",
                    fixTitle, diagnosticCode);
                return;
            }

            IElementFix? fix = FindElementFix(registration, fixTitle);
            if (fix is null)
            {
                _logger.LogWarning(
                    "The context menu fix {FixTitle} is unavailable for diagnostic {DiagnosticCode}",
                    fixTitle, diagnosticCode);
                return;
            }

            List<DiagnosticReportItemViewModel> rows =
                ResolveContextMenuRows(document!, diagnosticCode, scope);
            if (rows.Count == 0) return;

            // The context menu command runs in the Revit API context, so the whole action completes
            // synchronously: resolving the findings and applying the transaction do not go through the
            // external event of RevitTask.
            ApplyFixAsync(
                fix,
                rows[0].Report,
                ToReportActionScope(scope),
                () => Task.FromResult<IReadOnlyList<DiagnosticReportItemViewModel>>(rows),
                ExecuteTransactionWithErrorInCurrentContext,
                CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to apply the context menu fix {FixTitle} of diagnostic {DiagnosticCode}",
                fixTitle, diagnosticCode);
        }
    }

    private void ApplyElementIgnore(string diagnosticCode, ElementContextMenuScope scope)
    {
        if (string.IsNullOrWhiteSpace(diagnosticCode)) return;
        try
        {
            if (!TryGetActiveDocument(out Document? document)) return;
            List<DiagnosticReportItemViewModel> rows =
                ResolveContextMenuRows(document!, diagnosticCode, scope);
            if (rows.Count == 0) return;

            Element? triggerElement = null;
            ElementId? triggerElementId = null;
            foreach (DiagnosticReportItemViewModel row in rows)
            {
                if (row.Target is not Element element || TryGetElementId(element) is not { } elementId) continue;
                triggerElement = element;
                triggerElementId = elementId;
                break;
            }
            if (triggerElement is null || triggerElementId is null) return;

            ApplyIgnoreAsync(
                rows[0].Report,
                triggerElement,
                triggerElementId,
                ToReportActionScope(scope),
                () => Task.FromResult<IReadOnlyList<DiagnosticReportItemViewModel>>(rows),
                ExecuteTransactionWithErrorInCurrentContext,
                CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to ignore diagnostic {DiagnosticCode} from the context menu",
                diagnosticCode);
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "SonarAnalyzer",
        "S3267",
        Justification = "The loop avoids LINQ enumerator and closure allocations on every context menu click.")]
    private static IElementFix? FindElementFix(
        ElementDiagnosticRegistration registration, string fixTitle)
    {
        foreach (IElementFix fix in registration.Fixes)
            if (string.Equals(fix.Value, fixTitle, StringComparison.Ordinal))
                return fix;
        return null;
    }

    private bool TryGetActiveDocument(out Document? document)
    {
        document = _revitContext.ActiveDocument;
        return document is { IsValidObject: true };
    }

    private static ReportActionScope ToReportActionScope(ElementContextMenuScope scope) =>
        scope switch
        {
            ElementContextMenuScope.All => ReportActionScope.AllFindings,
            ElementContextMenuScope.ActiveView => ReportActionScope.ActiveView,
            ElementContextMenuScope.Selected => ReportActionScope.SelectedElements,
            _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, null),
        };
}

