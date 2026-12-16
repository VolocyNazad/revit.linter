// Showing and refreshing ignored findings on demand.

using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Revit.Async;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.DiagnosticReportPresenter.Infrastructure;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class DiagnosticReportViewModel
{
    // Documents whose findings were produced in this report session. Showing ignored findings visits only
    // these documents; an untouched open document is not checked just because the toggle is on.
    private readonly HashSet<string> _checkedDocumentTitles = new(StringComparer.Ordinal);
    private CancellationTokenSource? _ignoredLoadCancellation;
    private int _ignoredLoadGeneration;

    /// <summary>Gets or sets whether findings hidden by the ignore list are shown and exported.</summary>
    /// <remarks>
    /// The default is off. Turning it on loads the ignored findings of the checked documents through a
    /// separate ignored-only pass, so ordinary runs never check ignored diagnostics or elements. Turning it
    /// off drops the ignored rows again.
    /// </remarks>
    [ObservableProperty]
    public partial bool ShowIgnored { get; set; }

    partial void OnShowIgnoredChanged(bool value)
    {
        if (!value)
        {
            CancelIgnoredLoad();
            DiscardIgnoredRows();
            return;
        }

        Rows.Refresh();
        _ = LoadIgnoredFindingsAsync();
    }

    private void CancelIgnoredLoad()
    {
        _ignoredLoadGeneration++;
        CancellationTokenSource? cancellation = _ignoredLoadCancellation;
        _ignoredLoadCancellation = null;
        cancellation?.Cancel();
    }

    private async Task LoadIgnoredFindingsAsync()
    {
        CancelIgnoredLoad();
        CancellationTokenSource cancellation = new();
        _ignoredLoadCancellation = cancellation;
        int generation = _ignoredLoadGeneration;
        // One snapshot allocation: the hash set is copied on the UI thread and read only on the Revit thread.
        HashSet<string> titles = new(_checkedDocumentTitles, StringComparer.Ordinal);
        if (titles.Count == 0)
        {
            if (ReferenceEquals(_ignoredLoadCancellation, cancellation))
                _ignoredLoadCancellation = null;
            cancellation.Dispose();
            return;
        }

        try
        {
            List<DiagnosticReport> reports = await RevitTask.RunAsync(application =>
            {
                List<DiagnosticReport> collected = [];
                foreach (object item in application.Application.Documents)
                {
                    if (item is not Document document) continue;
                    if (cancellation.IsCancellationRequested) break;
                    if (document is not { IsValidObject: true } || document.IsLinked) continue;
                    if (!titles.Contains(document.Title)) continue;
                    if (!_ignoreListManager.HasEntries(document)) continue;

                    DiagnosticCollection result = _diagnosticService.CollectIgnored(document);
                    collected.AddRange(result.Reports);
                }
                return collected;
            });

            if (cancellation.IsCancellationRequested || generation != _ignoredLoadGeneration || !ShowIgnored)
                return;

            AddReports(reports);
        }
        catch (OperationCanceledException)
        {
            // The user hid the ignored rows or started another run before the pass finished.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to load ignored findings");
        }
        finally
        {
            if (ReferenceEquals(_ignoredLoadCancellation, cancellation))
                _ignoredLoadCancellation = null;
            cancellation.Dispose();
        }
    }

    private void AddReports(IReadOnlyList<DiagnosticReport> reports)
    {
        if (reports.Count == 0) return;

        List<DiagnosticReportItemViewModel> items = new(reports.Count);
        foreach (DiagnosticReport report in reports)
        {
            if (report.Document is not { IsValidObject: true } document) continue;
            items.Add(CreateItem(report, document.Title));
        }
        if (items.Count == 0) return;

        if (Collection is BatchObservableCollection<DiagnosticReportItemViewModel> batch)
            batch.AddRange(items);
        else
            foreach (DiagnosticReportItemViewModel item in items)
                Collection.Add(item);

        foreach (DiagnosticReportItemViewModel item in items)
        {
            RefreshVisualizationState(item);
            _checkedDocumentTitles.Add(item.DocumentTitle);
        }
        RememberIgnoredRows(items);
        RefreshFilters();
    }

    private void DiscardIgnoredRows()
    {
        List<DiagnosticReportItemViewModel> ignored = Collection.Where(item => item.IsIgnored).ToList();
        if (ignored.Count == 0) return;

        RemoveRows(ignored);
        if (SelectedReports.Count > 0)
        {
            HashSet<DiagnosticReportItemViewModel> ignoredSet = [.. ignored];
            for (int index = SelectedReports.Count - 1; index >= 0; index--)
            {
                if (ignoredSet.Contains(SelectedReports[index]))
                    SelectedReports.RemoveAt(index);
            }
        }
        if (SelectedReport is { IsIgnored: true })
            SelectedReport = null;
        RefreshFilters();
    }

    private void RememberIgnoredRows(IEnumerable<DiagnosticReportItemViewModel> items)
    {
        Dictionary<Document, HashSet<ElementId>>? idsByDocument = null;
        foreach (DiagnosticReportItemViewModel item in items)
        {
            if (!item.IsIgnored || item.TargetElementId is not { } targetId) continue;
            if (item.Report.Document is not { IsValidObject: true } document) continue;

            idsByDocument ??= [];
            if (!idsByDocument.TryGetValue(document, out HashSet<ElementId>? ids))
            {
                ids = [];
                idsByDocument[document] = ids;
            }
            ids.Add(targetId);
        }

        if (idsByDocument is null) return;
        foreach (KeyValuePair<Document, HashSet<ElementId>> pair in idsByDocument)
            _refreshScheduler.RememberIgnoredElements(pair.Key, pair.Value);
    }

    private void RememberIgnoredRow(DiagnosticReportItemViewModel item)
    {
        if (!item.IsIgnored || item.TargetElementId is not { } targetId) return;
        if (item.Report.Document is not { IsValidObject: true } document) return;
        _refreshScheduler.RememberIgnoredElement(document, targetId);
    }

    private bool IsOnDemand(string code)
    {
        if (_elementRegistrationsByCode.TryGetValue(code, out ElementDiagnosticRegistration? element))
            return element.Identity.RunsOnDemand;

        IReadOnlyList<DocumentDiagnosticRegistration> registrations = GetCatalogSnapshot().DocumentDiagnostics;
        for (int index = 0; index < registrations.Count; index++)
        {
            if (string.Equals(registrations[index].Identity.Code, code, StringComparison.Ordinal))
                return registrations[index].Identity.RunsOnDemand;
        }
        return false;
    }
}
