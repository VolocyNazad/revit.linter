// Fix creation and execution, ignore fixes and transaction helpers.

using Autodesk.Revit.UI;
using Revit.Linter.ThemeManaging.Controls;
using Microsoft.Extensions.Logging;
using Revit.Async;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.DiagnosticReportPresenter.Infrastructure;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.ElementIgnoring.Abstractions.Models;
using Revit.Linter.FixReportProvider.Abstractions.Models;
using Revit.Linter.Presentation.ViewModels;
using System.Text;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class DiagnosticReportViewModel
{
    internal List<FixViewModel> CreateFixes(DiagnosticReport report, bool isIgnored, bool isDocumentIgnored)
    {
        if (report.Target is Element element)
        {
            var doc = report.Document;
            if (doc is not { IsValidObject: true }) return [];

            // Fixes are built lazily when the UI first shows the row, by which time the target
            // may have been deleted or undone; reading Id on such an element throws.
            ElementId? maybeElementId = TryGetElementId(element);
            if (maybeElementId is null)
            {
                _logger.LogDebug(
                    "Fixes are unavailable for diagnostic {DiagnosticCode}: target element is no longer valid",
                    report.Code);
                return [];
            }
            ElementId elementId = maybeElementId;

            List<FixViewModel> result = GetCatalogSnapshot().ElementDiagnostics.SelectMany(registration => registration.Fixes)
                .Where(i => i.Identity.Code == report.Code)
                .SelectMany(i =>
                {
                    List<FixViewModel> fixes = [];

                    PathIcon fixIcon = CreateLightbulbIcon();
                    FixViewModel fix = new() {
                        Icon = fixIcon,
                        Title = i.Value,
                        FixDelegate = async (cancellationToken) => {
                            if (doc is null or { IsValidObject: false }) return;

                            if (!element.IsValidObject) return;

                            if (i is IElementFixConfirmation confirmation
                                && !await _confirmationDialog.Show(
                                    new ConfirmationDialogRequest(
                                        i is IElementFixConfirmationDetails details
                                            ? details.GetConfirmationMessage(element)
                                            : confirmation.ConfirmationMessage,
                                        confirmation.ConfirmationButtonText),
                                    cancellationToken))
                            {
                                return;
                            }

                            string transactionName = i.Value;
                            (bool success, string? error) = await ExecuteTransactionWithError(
                                doc, transactionName, () => ExecuteFix(
                                    i, CreateFixContext(report.Document, report.TargetDependencies, element), element),
                                cancellationToken);

                            string message = GetLocalizedString(success
                                ? "fixElementSucceeded_message"
                                : "fixElementFailed_message");
                            _fixReportSender.Send(new FixReport(
                                i.Identity.Code, report.Document.Title, new(message, ("elementId", elementId))));
                            if (success) ReportFixApplied(report.Code);

                            if (!success)
                            {
                                string resolvedMessage = message.Replace("{elementId}", elementId.ToString());
                                string dialogMessage = string.IsNullOrWhiteSpace(error)
                                    ? resolvedMessage
                                    : resolvedMessage + Environment.NewLine
                                        + GetLocalizedString("details_message", error ?? string.Empty);
                                await _dialog.Show(new DialogRequest(dialogMessage), cancellationToken);
                            }
                        }
                    };
                    fixes.Add(fix);
                    fixes.Add(CreateScopeFix(
                        CreateLightbulbIcon(),
                        i.Value,
                        (scope, cancellationToken) =>
                            RunFixInScopeAsync(i, report, scope, cancellationToken)));
                    return fixes;
                }).ToList();
            if (isIgnored)
            {
                result.Add(CreateElementUnignoreFix(report, element, elementId, isDocumentIgnored));
            }
            else
            {
                PathIcon icon = CreateLightbulbIcon();
                FixViewModel ignoreFix = new()
                {
                    Icon = icon,
                    Title = IgnoreFixTitle,
                    FixDelegate = async (cancellationToken) =>
                    {
                        if (doc is null or { IsValidObject: false }) return;

                        if (!element.IsValidObject) return;

                        string? feedbackMessage = null;
                        string transactionName = GetLocalizedString("ignoreElement_transaction");
                        bool success = await ExecuteTransaction(doc, transactionName, () => {
                                var feedback = _ignoreElementProvider.Ignore(report.Code, element);
                                feedbackMessage = feedback.Message;
                                return feedback.Result == IgnoreElementResult.Success;
                            }, cancellationToken);

                        string message = !success
                            ? IgnoreElementFailedMessage + Environment.NewLine
                                + GetLocalizedString("details_message", feedbackMessage ?? string.Empty)
                            : IgnoreElementSucceededMessage;
                        _fixReportSender.Send(new FixReport(
                            report.Code, report.Document.Title, new(message, ("elementId", elementId))));
                        if (success)
                        {
                            ReportIgnoreApplied(report.Code);
                            // The ignore guarantees the next run will not report this finding, and the
                            // ignored element itself is untouched, so no change event removes the stale row.
                            RemoveIgnoredRows(doc, report.Code, [elementId]);
                        }

                        if (!success)
                        {
                            string resolvedMessage = message.Replace("{elementId}", elementId.ToString());
                            await _dialog.Show(new DialogRequest(resolvedMessage), cancellationToken);
                        }
                    }
                };
                Func<ReportActionScope, CancellationToken, Task> ignoreApply =
                    (scope, cancellationToken) =>
                        RunIgnoreInScopeAsync(report, element, elementId, scope, cancellationToken);
                result.Add(ignoreFix);
                result.AddRange(CreateIgnoreScopeFixes(ignoreApply));
            }
            return result;
        }
        else if (report.Target is Document document)
        {
            if (document is not { IsValidObject: true }) return [];
            string documentTitle = document.Title;
            return GetCatalogSnapshot().DocumentDiagnostics.SelectMany(registration => registration.Fixes)
                .Where(i => i.Identity.Code == report.Code)
                .Where(i => i is not IDocumentFixAvailability availability
                    || availability.IsAvailable(document))
                .Select(i =>
                {
                    PathIcon icon = CreateLightbulbIcon();
                    FixViewModel fix = new() {
                        Icon = icon,
                        Title = i.Value,
                        FixDelegate = async (cancellationToken) => {
                            if (document is null or { IsValidObject: false }) return;

                            Func<bool> execute;
                            if (i is IDocumentFixViewChoice viewChoice)
                            {
                                (ElementId Id, string Name)[] views = GetViewChoices(document, viewChoice);
                                if (views.Length == 0) return;

                                ElementId? activeViewId = TryGetActiveViewId(document);
                                int selectedIndex = activeViewId is { } id
                                    ? Array.FindIndex(views, view => view.Id.Equals(id))
                                    : -1;
                                if (selectedIndex < 0) selectedIndex = 0;

                                int? chosenIndex = await _choiceDialog.Show(
                                    new ChoiceDialogRequest(
                                        viewChoice.ChoiceMessage,
                                        viewChoice.ChoiceSelectLabel,
                                        viewChoice.ChoiceButtonText,
                                        views.Select(view => view.Name).ToArray(),
                                        selectedIndex),
                                    cancellationToken);
                                if (chosenIndex is null) return;

                                ElementId chosenViewId = views[chosenIndex.Value].Id;
                                execute = () => viewChoice.Execute(document, chosenViewId);
                            }
                            else
                            {
                                if (i is IDocumentFixConfirmation confirmation
                                    && !await _confirmationDialog.Show(
                                        new ConfirmationDialogRequest(
                                            confirmation.ConfirmationMessage,
                                            confirmation.ConfirmationButtonText),
                                        cancellationToken))
                                {
                                    return;
                                }

                                execute = () => i.Execute(document);
                            }

                            string transactionName = i.Value;
                            (bool success, string? error) = await ExecuteTransactionWithError(
                                document, transactionName, execute, cancellationToken);

                            string message = GetLocalizedString(success
                                ? "fixDocumentSucceeded_message"
                                : "fixDocumentFailed_message");
                            _fixReportSender.Send(new FixReport(
                                i.Identity.Code, report.Document.Title,
                                new(message, ("documentTitle", documentTitle))));
                            if (success) ReportFixApplied(report.Code);

                            if (!success)
                            {
                                string resolvedMessage = message.Replace("{documentTitle}", documentTitle);
                                string dialogMessage = string.IsNullOrWhiteSpace(error)
                                    ? resolvedMessage
                                    : resolvedMessage + Environment.NewLine
                                        + GetLocalizedString("details_message", error ?? string.Empty);
                                await _dialog.Show(new DialogRequest(dialogMessage), cancellationToken);
                            }
                        }
                    };
                    return fix;
                }).Append(isIgnored
                    ? CreateDocumentUnignoreFix(report, document, documentTitle)
                    : CreateDocumentIgnoreFix(report, document, documentTitle)).ToList();
        }
        return [];
    }

    private static FixViewModel CreateScopeFix(
        object icon,
        string title,
        Func<ReportActionScope, CancellationToken, Task> apply)
        => CreateScopeMenu(
            icon,
            GetLocalizedString("scope_title", title),
            [
                (ReportActionScope.VisibleRows, GetLocalizedString("scope_visibleRows_text")),
                (ReportActionScope.SelectedRows, GetLocalizedString("scope_selectedRows_text")),
                (ReportActionScope.SelectedElements, GetLocalizedString("scope_selectedElements_text")),
                (ReportActionScope.ActiveView, GetLocalizedString("scope_activeView_text")),
                (ReportActionScope.AllFindings, GetLocalizedString("scope_allFindings_text")),
            ],
            apply);

    private static IReadOnlyList<FixViewModel> CreateIgnoreScopeFixes(
        Func<ReportActionScope, CancellationToken, Task> apply)
        =>
        [
            CreateScopeMenu(
                CreateLightbulbIcon(),
                GetLocalizedString("ignore_only_title"),
                [
                    (ReportActionScope.VisibleRows, GetLocalizedString("scope_visibleRows_text")),
                    (ReportActionScope.SelectedRows, GetLocalizedString("scope_selectedRows_text")),
                ],
                apply),
            CreateScopeMenu(
                CreateLightbulbIcon(),
                GetLocalizedString("ignore_for_title"),
                [
                    (ReportActionScope.SelectedElements, GetLocalizedString("ignore_scope_selectedElements_text")),
                    (ReportActionScope.ActiveView, GetLocalizedString("ignore_scope_activeView_text")),
                    (ReportActionScope.AllFindings, GetLocalizedString("ignore_scope_allElements_text")),
                ],
                apply),
        ];

    private static FixViewModel CreateScopeMenu(
        object icon,
        string title,
        IReadOnlyList<(ReportActionScope Scope, string Label)> items,
        Func<ReportActionScope, CancellationToken, Task> apply)
        => new()
        {
            Icon = icon,
            Title = title,
            ChildrenFactory = () =>
            [
                .. items.Select(item => new FixViewModel
                {
                    Title = item.Label,
                    FixDelegate = cancellationToken => apply(item.Scope, cancellationToken)
                })
            ]
        };

    private async Task RunFixInScopeAsync(
        IElementFix fix,
        DiagnosticReport report,
        ReportActionScope scope,
        CancellationToken cancellationToken)
    {
        Document? document = report.Document;
        if (document is null or { IsValidObject: false }) return;

        IReadOnlyList<DiagnosticReportItemViewModel> targets =
            await ResolveScopeRowsAsync(report, scope);
        targets = [.. targets.Where(row => row.Target is Element element && TryGetElementId(element) is not null)];
        if (targets.Count == 0)
        {
            await ShowEmptyScopeMessageAsync(cancellationToken);
            return;
        }

        if (fix is IElementFixConfirmation confirmation
            && !await _confirmationDialog.Show(
                new ConfirmationDialogRequest(
                    confirmation.ConfirmationMessage,
                    confirmation.ConfirmationButtonText),
                cancellationToken))
        {
            return;
        }

        StringBuilder errors = new();
        bool hasErrors = false;
        string transactionName = GetLocalizedString("scope_title", fix.Value);
        _logger.LogInformation(
            "Applying fix {FixTitle} to {TargetCount} findings in scope {Scope} for diagnostic {DiagnosticCode}",
            fix.Value, targets.Count, scope, report.Code);

        // The transaction is always committed (we return true) so that successfully fixed
        // elements are not rolled back just because some elements could not be fixed.
        (bool applied, string? error) = await ExecuteTransactionWithError(document, transactionName, () =>
        {
            foreach (DiagnosticReportItemViewModel reportItem in targets)
            {
                if (reportItem.Target is not Element element) continue;

                ElementId? rowElementId = TryGetElementId(element);
                if (rowElementId is null) continue;

                try
                {
                    bool result = ExecuteFix(
                        fix, CreateFixContext(document, reportItem.TargetDependencies, element), element);
                    if (!result)
                    {
                        hasErrors = true;
                        errors.AppendLine(GetLocalizedString(
                            "fixElementFailed_message") + $" (id: {rowElementId})");
                    }
                }
                catch (Exception ex)
                {
                    hasErrors = true;
                    _logger.LogDebug(
                        ex,
                        "Bulk fix {FixCode} failed for element {ElementId} of diagnostic {DiagnosticCode}",
                        fix.Identity.Code,
                        rowElementId,
                        report.Code);
                    errors.AppendLine($"id {rowElementId}: {ex.Message}");
                }
            }
            return true;
        }, cancellationToken);
        if (!applied)
        {
            hasErrors = true;
            if (!string.IsNullOrWhiteSpace(error)) errors.AppendLine(error);
        }

        string message = GetLocalizedString(hasErrors
            ? "fixElementsFailed_message"
            : "fixElementsSucceeded_message");
        _fixReportSender.Send(new FixReport(
            fix.Identity.Code, report.Document.Title, new(message)));
        if (!hasErrors) ReportFixApplied(report.Code);

        if (hasErrors)
        {
            string dialogMessage = message + Environment.NewLine
                + GetLocalizedString("details_message", errors.ToString());

            bool retry = await _confirmationDialog.Show(
                new ConfirmationDialogRequest(dialogMessage, RetryTitle), cancellationToken);

            // Already-fixed elements have become invalid (IsValidObject == false) and will be
            // skipped on the next pass — a retry will only affect the remaining problem elements.
            if (retry) await RunFixInScopeAsync(fix, report, scope, cancellationToken);
        }
    }

    private async Task RunIgnoreInScopeAsync(
        DiagnosticReport report,
        Element triggerElement,
        ElementId triggerElementId,
        ReportActionScope scope,
        CancellationToken cancellationToken)
    {
        Document? doc = report.Document;
        if (doc is null or { IsValidObject: false }) return;
        if (!triggerElement.IsValidObject) return;

        IReadOnlyList<DiagnosticReportItemViewModel> scopeRows =
            await ResolveScopeRowsAsync(report, scope);
        List<(Element Element, ElementId Id)> targets = [];
        foreach (DiagnosticReportItemViewModel reportItem in scopeRows)
        {
            if (reportItem.Target is not Element targetElement) continue;
            if (TryGetElementId(targetElement) is not { } rowId) continue;
            targets.Add((targetElement, rowId));
        }

        if (targets.Count == 0)
        {
            await ShowEmptyScopeMessageAsync(cancellationToken);
            return;
        }

        StringBuilder feedbackMessage = new();
        bool hasErrors = false;
        string transactionName = GetLocalizedString("ignoreElements_transaction");
        _logger.LogInformation(
            "Ignoring {TargetCount} findings in scope {Scope} for diagnostic {DiagnosticCode}",
            targets.Count, scope, report.Code);

        // The targets are collected before the transaction: the provider call is atomic, so
        // a failure rolls nothing back, and a success makes every collected row stale at once.
        (bool applied, string? error) = await ExecuteTransactionWithError(doc, transactionName, () => {
                try
                {
                    var feedback = _ignoreElementProvider.IgnoreMany(
                        report.Code, targets.Select(target => target.Element));
                    if (!string.IsNullOrEmpty(feedback.Message))
                    {
                        feedbackMessage.Append(feedback.Message);
                        feedbackMessage.Append(Environment.NewLine);
                    }
                    if (feedback.Result == IgnoreElementResult.Failed) hasErrors = true;
                }
                catch (Exception ex)
                {
                    hasErrors = true;
                    _logger.LogDebug(
                        ex,
                        "Failed to ignore elements for diagnostic {DiagnosticCode}",
                        report.Code);
                    feedbackMessage.Append(ex.Message);
                    feedbackMessage.Append(Environment.NewLine);
                }
                return true;
            }, cancellationToken);
        if (!applied)
        {
            hasErrors = true;
            if (!string.IsNullOrWhiteSpace(error)) feedbackMessage.Append(error);
        }

        string message = GetLocalizedString(hasErrors
            ? "ignoreElementsFailed_message"
            : "ignoreElementsSucceeded_message");
        _fixReportSender.Send(new FixReport(
            report.Code, report.Document.Title, new(message, ("elementId", triggerElementId))));
        if (!hasErrors)
        {
            ReportIgnoreApplied(report.Code);
            RemoveIgnoredRows(
                doc, report.Code, targets.Select(target => target.Id));
        }

        if (hasErrors)
        {
            string dialogMessage = message + Environment.NewLine
                + GetLocalizedString("details_message", feedbackMessage.ToString());

            bool retry = await _confirmationDialog.Show(
                new ConfirmationDialogRequest(dialogMessage, RetryTitle), cancellationToken);

            // Already-ignored elements will disappear from the report (the diagnostic will
            // no longer trigger for them), so a retry will only affect the remaining problem elements.
            if (retry)
                await RunIgnoreInScopeAsync(report, triggerElement, triggerElementId, scope, cancellationToken);
        }
    }

    private async Task<IReadOnlyList<DiagnosticReportItemViewModel>> ResolveScopeRowsAsync(
        DiagnosticReport report,
        ReportActionScope scope)
    {
        Document document = report.Document;
        if (document is not { IsValidObject: true }) return [];

        IReadOnlyList<DiagnosticReportItemViewModel> allRows = Array.Empty<DiagnosticReportItemViewModel>();
        IReadOnlyList<DiagnosticReportItemViewModel> visibleRows = Array.Empty<DiagnosticReportItemViewModel>();
        IReadOnlyList<DiagnosticReportItemViewModel> selectedRows = Array.Empty<DiagnosticReportItemViewModel>();

        if (scope is ReportActionScope.AllFindings or ReportActionScope.SelectedElements or ReportActionScope.ActiveView)
        {
            allRows = [.. Collection];
        }
        else if (scope == ReportActionScope.VisibleRows)
        {
            visibleRows = CollectionViewSource?.View.Cast<DiagnosticReportItemViewModel>().ToArray() ?? [];
        }
        else if (scope == ReportActionScope.SelectedRows)
        {
            HashSet<DiagnosticReportItemViewModel> currentRows = [.. Collection];
            selectedRows = [.. SelectedReports.Where(currentRows.Contains)];
        }

        IEnumerable<ElementId>? elementIds = null;
        if (scope is ReportActionScope.SelectedElements or ReportActionScope.ActiveView)
        {
            try
            {
                elementIds = await RevitTask.RunAsync(
                    application => ResolveScopeElementIds(application, document, scope));
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to read the element scope {Scope} for diagnostic {DiagnosticCode}",
                    scope,
                    report.Code);
                return [];
            }
        }

        string documentTitle = document.Title;
        return ReportActionScopeSelection.Select(
            scope,
            allRows,
            visibleRows,
            selectedRows,
            elementIds,
            row => row.TargetElementId,
            row => row.Target is Element
                && string.Equals(row.Code, report.Code, StringComparison.Ordinal)
                && string.Equals(row.DocumentTitle, documentTitle, StringComparison.Ordinal));
    }

    // Runs in the Revit API context because the selection and the active view belong to the active UI document.
    private static ICollection<ElementId> ResolveScopeElementIds(
        UIApplication application,
        Document document,
        ReportActionScope scope)
    {
        UIDocument? uiDocument = application.ActiveUIDocument;
        if (uiDocument?.Document is not { } activeDocument || !activeDocument.Equals(document))
            return Array.Empty<ElementId>();

        if (scope == ReportActionScope.SelectedElements)
            return new HashSet<ElementId>(uiDocument.Selection.GetElementIds());
        if (scope != ReportActionScope.ActiveView) return Array.Empty<ElementId>();

        View? activeView = uiDocument.ActiveView ?? document.ActiveView;
        if (activeView is null) return Array.Empty<ElementId>();

        HashSet<ElementId> elementIds = [activeView.Id];
        elementIds.UnionWith(
            new FilteredElementCollector(document, activeView.Id)
                .WhereElementIsNotElementType()
                .ToElementIds());
        return elementIds;
    }

    private Task ShowEmptyScopeMessageAsync(CancellationToken cancellationToken) =>
        _dialog.Show(new DialogRequest(GetLocalizedString("scopeEmpty_message")), cancellationToken);

    /// <summary>
    /// Creates the lightbulb icon that marks a fix menu, colored by the current theme.
    /// </summary>
    /// <returns>An icon whose foreground follows the <c>LinterHighlightIconBrush</c> resource.</returns>
    /// <remarks>
    /// The icon is created for every fix row, so the brush is taken through a resource reference instead
    /// of a hard-coded color: a theme switch repaints the icon without recreating the rows.
    /// </remarks>
    private static PathIcon CreateLightbulbIcon()
    {
        PathIcon icon = new() { Kind = IconKind.Lightbulb };
        icon.SetResourceReference(PathIcon.ForegroundProperty, "LinterHighlightIconBrush");
        return icon;
    }

    private FixViewModel CreateElementUnignoreFix(
        DiagnosticReport report,
        Element element,
        ElementId elementId,
        bool isDocumentIgnored)
    {
        PathIcon icon = CreateLightbulbIcon();
        return new()
        {
            Icon = icon,
            Title = UnignoreFixTitle,
            FixDelegate = async cancellationToken =>
            {
                Document? document = report.Document;
                if (document is not { IsValidObject: true }) return;
                if (!isDocumentIgnored && !element.IsValidObject) return;

                string documentTitle = document.Title;
                List<DiagnosticReportItemViewModel> affectedRows = Collection
                    .Where(item => IsIgnoredRow(item, report.Code, documentTitle)
                        && (isDocumentIgnored
                            ? item.IsDocumentIgnored
                            : item.TargetElementId is { } targetId && targetId.Equals(elementId)))
                    .ToList();
                string transactionName = GetLocalizedString(isDocumentIgnored
                    ? "unignoreDocument_transaction"
                    : "unignoreElement_transaction");
                (bool success, string? error) = await ExecuteTransactionWithError(
                    document,
                    transactionName,
                    () => isDocumentIgnored
                        ? _ignoreListManager.RemoveDocument(report.Code, document)
                        : _ignoreListManager.Remove(report.Code, element),
                    cancellationToken);

                string messageKey = (isDocumentIgnored, success) switch
                {
                    (true, true) => "unignoreDocumentSucceeded_message",
                    (true, false) => "unignoreDocumentFailed_message",
                    (false, true) => "unignoreElementSucceeded_message",
                    (false, false) => "unignoreElementFailed_message",
                };
                string message = GetLocalizedString(messageKey);
                _fixReportSender.Send(new FixReport(
                    report.Code,
                    documentTitle,
                    isDocumentIgnored
                        ? new(message, ("documentTitle", documentTitle))
                        : new(message, ("elementId", elementId))));
                if (!success)
                {
                    string resolvedMessage = isDocumentIgnored
                        ? message.Replace("{documentTitle}", documentTitle)
                        : message.Replace("{elementId}", elementId.ToString());
                    string dialogMessage = string.IsNullOrWhiteSpace(error)
                        ? resolvedMessage
                        : resolvedMessage + Environment.NewLine
                            + GetLocalizedString("details_message", error ?? string.Empty);
                    await _dialog.Show(new DialogRequest(dialogMessage), cancellationToken);
                    return;
                }

                ApplyUnignoredRows(report.Code, affectedRows);
            }
        };
    }

    private FixViewModel CreateDocumentUnignoreFix(
        DiagnosticReport report,
        Document document,
        string documentTitle)
    {
        PathIcon icon = CreateLightbulbIcon();
        return new()
        {
            Icon = icon,
            Title = UnignoreFixTitle,
            FixDelegate = async cancellationToken =>
            {
                if (document is not { IsValidObject: true }) return;

                List<DiagnosticReportItemViewModel> affectedRows = Collection
                    .Where(item => IsIgnoredRow(item, report.Code, documentTitle) && item.IsDocumentIgnored)
                    .ToList();
                string transactionName = GetLocalizedString("unignoreDocument_transaction");
                (bool success, string? error) = await ExecuteTransactionWithError(
                    document,
                    transactionName,
                    () => _ignoreListManager.RemoveDocument(report.Code, document),
                    cancellationToken);

                string message = GetLocalizedString(success
                    ? "unignoreDocumentSucceeded_message"
                    : "unignoreDocumentFailed_message");
                _fixReportSender.Send(new FixReport(
                    report.Code, documentTitle, new(message, ("documentTitle", documentTitle))));
                if (!success)
                {
                    string resolvedMessage = message.Replace("{documentTitle}", documentTitle);
                    string dialogMessage = string.IsNullOrWhiteSpace(error)
                        ? resolvedMessage
                        : resolvedMessage + Environment.NewLine
                            + GetLocalizedString("details_message", error ?? string.Empty);
                    await _dialog.Show(new DialogRequest(dialogMessage), cancellationToken);
                    return;
                }

                ApplyUnignoredRows(report.Code, affectedRows);
            }
        };
    }

    private static bool IsIgnoredRow(DiagnosticReportItemViewModel item, string code, string documentTitle) =>
        string.Equals(item.Code, code, StringComparison.Ordinal)
        && string.Equals(item.DocumentTitle, documentTitle, StringComparison.Ordinal)
        && item.IsIgnored;

    // The removal event fires inside the writing transaction and may already have dropped the stale
    // rows before the command returns. An on-demand check does not run again in the background, so its
    // row is put back as an active finding; a check that updates automatically gets its row recreated
    // by the scheduled refresh, which avoids a duplicate.
    private void ApplyUnignoredRows(string code, IReadOnlyList<DiagnosticReportItemViewModel> rows)
    {
        if (rows.Count == 0) return;

        // A single un-ignore normally affects one row, so a linear Contains avoids copying the whole
        // report into a hash set. A document-level un-ignore can affect thousands of rows and pays for
        // the set once instead of scanning the report per row.
        HashSet<DiagnosticReportItemViewModel>? present = null;
        bool? onDemand = null;
        bool changed = false;
        foreach (DiagnosticReportItemViewModel row in rows)
        {
            bool isPresent = rows.Count == 1
                ? Collection.Contains(row)
                : (present ??= [.. Collection]).Contains(row);
            if (!isPresent)
            {
                onDemand ??= IsOnDemand(code);
                if (!ShowIgnored || !onDemand.Value) continue;

                row.SetIgnoredState(false, false);
                Collection.Add(row);
                changed = true;
                continue;
            }

            row.SetIgnoredState(false, false);
            changed = true;
        }

        if (changed) RefreshFilters();
    }

    private FixViewModel CreateDocumentIgnoreFix(DiagnosticReport report, Document document, string documentTitle)
    {
        PathIcon icon = CreateLightbulbIcon();
        return new()
        {
            Icon = icon,
            Title = IgnoreFixTitle,
            FixDelegate = async (cancellationToken) =>
            {
                if (document is not { IsValidObject: true }) return;

                string? feedbackMessage = null;
                string transactionName = GetLocalizedString("ignoreDocument_transaction");
                bool success = await ExecuteTransaction(document, transactionName, () => {
                        var feedback = _ignoreElementProvider.IgnoreDocument(report.Code, document);
                        feedbackMessage = feedback.Message;
                        return feedback.Result == IgnoreElementResult.Success;
                    }, cancellationToken);

                string message = !success
                    ? IgnoreDocumentFailedMessage + Environment.NewLine
                        + GetLocalizedString("details_message", feedbackMessage ?? string.Empty)
                    : IgnoreDocumentSucceededMessage;
                _fixReportSender.Send(new FixReport(
                    report.Code, report.Document.Title, new(message, ("documentTitle", documentTitle))));
                if (success)
                {
                    ReportIgnoreApplied(report.Code);
                    // A document-level ignore suppresses every finding of the code in this document,
                    // so all of its rows are stale, and no change event removes them.
                    RemoveIgnoredDocumentRows(document, report.Code);
                }

                if (!success)
                {
                    string resolvedMessage = message.Replace("{documentTitle}", documentTitle);
                    await _dialog.Show(new DialogRequest(resolvedMessage), cancellationToken);
                }
            }
        };
    }

    private void ReportFixApplied(string diagnosticCode)
        => _activityStream.Publish(new FixAppliedActivity(diagnosticCode));

    private void ReportIgnoreApplied(string diagnosticCode)
        => _activityStream.Publish(new IgnoreAppliedActivity(diagnosticCode));

    /// <summary>
    /// Removes the report rows the ignore just made stale: their findings will no longer be produced.
    /// </summary>
    /// <param name="document">The document the ignore was written to.</param>
    /// <param name="code">The ignored diagnostic code.</param>
    /// <param name="ignoredIds">The ignored element identifiers.</param>
    private void RemoveIgnoredRows(Document document, string code, IEnumerable<ElementId> ignoredIds)
    {
        string documentTitle = document.Title;
        HashSet<ElementId> ids = [.. ignoredIds];
        // The identifiers are remembered for an undo: the storage change that reverts an ignore never
        // names the affected elements, so the rows could otherwise not be restored.
        _refreshScheduler.RememberIgnoredElements(document, ids);

        List<DiagnosticReportItemViewModel> stale = Collection
            .Where(item => string.Equals(item.Code, code, StringComparison.Ordinal)
                && string.Equals(item.DocumentTitle, documentTitle, StringComparison.Ordinal)
                && item.TargetElementId is { } targetId
                && ids.Contains(targetId))
            .ToList();
        if (stale.Count == 0) return;

        if (ShowIgnored)
        {
            foreach (DiagnosticReportItemViewModel row in stale)
                row.SetIgnoredState(true, row.IsDocumentIgnored);
            RefreshFilters();
            return;
        }

        RemoveRows(stale);
        RefreshFilters();
        _logger.LogDebug(
            "Removed {RowCount} ignored rows of diagnostic {DiagnosticCode}",
            stale.Count, code);
    }

    /// <summary>
    /// Removes every report row of a document-level ignore: the whole code is suppressed in the document.
    /// </summary>
    /// <param name="document">The ignored document.</param>
    /// <param name="code">The ignored diagnostic code.</param>
    private void RemoveIgnoredDocumentRows(Document document, string code)
    {
        string documentTitle = document.Title;
        List<DiagnosticReportItemViewModel> stale = Collection
            .Where(item => string.Equals(item.Code, code, StringComparison.Ordinal)
                && string.Equals(item.DocumentTitle, documentTitle, StringComparison.Ordinal))
            .ToList();

        HashSet<ElementId> removedIds = [];
        foreach (DiagnosticReportItemViewModel row in stale)
            if (row.TargetElementId is { } targetId) removedIds.Add(targetId);

        _refreshScheduler.RememberIgnoredElements(document, removedIds);
        if (stale.Count == 0) return;

        if (ShowIgnored)
        {
            foreach (DiagnosticReportItemViewModel row in stale)
                row.SetIgnoredState(true, true);
            RefreshFilters();
            return;
        }

        RemoveRows(stale);
        RefreshFilters();
        _logger.LogDebug(
            "Removed {RowCount} ignored rows of diagnostic {DiagnosticCode}",
            stale.Count, code);
    }

    // One ignored document-level finding removes thousands of rows at once. Removing them one by one
    // makes the sorted view re-index the report after every row, which took seconds on ten thousand
    // rows; a single reset notification re-reads the visible rows once.
    private void RemoveRows(IReadOnlyCollection<DiagnosticReportItemViewModel> rows)
    {
        if (Collection is BatchObservableCollection<DiagnosticReportItemViewModel> batch)
        {
            batch.RemoveRange(rows);
            return;
        }

        foreach (DiagnosticReportItemViewModel row in rows)
            Collection.Remove(row);
    }

    /// <summary>
    /// Resolves the views a document fix offers to the names shown in the choice dialog.
    /// </summary>
    /// <param name="document">The document the fix belongs to.</param>
    /// <param name="viewChoice">The fix that asks for a view.</param>
    /// <returns>The view identifiers with their names, in the order the fix returned them.</returns>
    private static (ElementId Id, string Name)[] GetViewChoices(
        Document document, IDocumentFixViewChoice viewChoice)
    {
        List<(ElementId Id, string Name)> views = [];
        foreach (ElementId viewId in viewChoice.GetViewIds(document))
        {
            try
            {
                if (document.GetElement(viewId) is View view)
                    views.Add((view.Id, view.Name));
            }
            catch (Exception)
            {
                // A view deleted after the list was collected cannot be shown or chosen.
            }
        }

        return [.. views];
    }

    /// <summary>Reads the active view identifier, treating an unreadable active view as absent.</summary>
    private static ElementId? TryGetActiveViewId(Document document)
    {
        try
        {
            return document.ActiveView?.Id;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static ElementFixContext CreateFixContext(
        Document document,
        object[]? dependencies,
        Element target)
    {
        ElementId[] dependencyIds = dependencies?
            .OfType<Element>()
            .Where(dependency => dependency.IsValidObject && dependency.Document.Equals(document))
            .Select(dependency => dependency.Id)
            .ToArray() ?? [];
        var elementSets = new Dictionary<string, IReadOnlyCollection<ElementId>>
        {
            [ElementVisualizationSetKeys.Target] = [target.Id],
            [ElementVisualizationSetKeys.Dependencies] = dependencyIds
        };
        return new(document, elementSets);
    }

    private static bool ExecuteFix(IElementFix fix, ElementFixContext context, Element target) =>
        fix is IElementSetFix elementSetFix
            ? elementSetFix.Execute(context)
            : fix.Execute(target);

    private static async Task<bool> ExecuteTransaction(
        Document document, string transactionName, Func<bool> action, CancellationToken cancellationToken)
    {
        (bool success, _) = await ExecuteTransactionWithError(document, transactionName, action, cancellationToken);
        return success;
    }

    private static Task<(bool Success, string? Error)> ExecuteTransactionWithError(
        Document document, string transactionName, Func<bool> action, CancellationToken cancellationToken)
        => RevitTask.RunAsync(_ => {
            cancellationToken.ThrowIfCancellationRequested();

            using Transaction transaction = new(document, transactionName);
            try
            {
                if (transaction.Start() != TransactionStatus.Started)
                    return (false, (string?)GetLocalizedString("transactionStartFailed_message"));
                if (!action())
                    return (false, (string?)GetLocalizedString("operationFailed_message"));

                return (transaction.Commit() == TransactionStatus.Committed, (string?)null);
            }
            catch (Exception ex)
            {
                return (false, (string?)ex.Message);
            }
        });
}
