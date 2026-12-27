using Revit.Linter.Localization;
using IDotUnderstand;
// Clipboard, tag filtering and report export commands.

using CommunityToolkit.Mvvm.Input;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class DiagnosticReportViewModel
{
    #region [CopyToClipboard] Command - Copy text to clipboard

    /// <summary>
    /// Copies the text of a report row to the clipboard.
    /// </summary>
    /// <param name="item">The row whose text is copied.</param>
    /// <remarks>
    /// A refused or busy clipboard is reported by <see cref="IClipboardService"/>; the command has no
    /// further effect to undo, so the failure stays silent for the user.
    /// </remarks>
    [RelayCommand]
    private void CopyToClipboard(object item) => _clipboardService.TrySetText(item.ToString() ?? string.Empty);

    #endregion

    #region [FilterByTag] Command - Filter by tag

    /// <summary>
    /// Puts a row tag into the search box, so the list shows the findings that carry it.
    /// </summary>
    /// <param name="tag">The tag clicked in a row.</param>
    [RelayCommand]
    private void FilterByTag(string? tag)
    {
        if (tag is null || string.IsNullOrWhiteSpace(tag)) return;
        SearchField = DiagnosticSearchQuery.FormatTag(tag);
    }

    #endregion

    #region [Export] Command - Export

    /// <summary> Export </summary>
    [RelayCommand]
    private void Export()
    {
        List<DiagnosticReportExportItem> items = (CollectionViewSource?.View
            .Cast<object>()
            .OfType<DiagnosticReportItemViewModel>() ?? [])
            .Select(item => new DiagnosticReportExportItem(
                item.Severity.ToString(),
                item.SeverityText,
                item.Code,
                item.MessageText,
                item.DocumentTitle,
                new DateTimeOffset(item.Created),
                item.IsObsolete,
                string.IsNullOrWhiteSpace(item.ObsoleteDescription) ? null : item.ObsoleteDescription,
                item.TargetElementId?.ToString(),
                item.TargetDependencyElementIds
                    .Select(elementId => elementId.ToString())
                    .ToArray(),
                item.Tags))
            .ToList();

        DiagnosticReportExportLabels labels = DiagnosticReportExportLabelsFactory.Create(
            DiagnosticReportExportLocalizations.GetString,
            DiagnosticSeverityLocalizations.GetString);
        DiagnosticReportExportRequest request = DiagnosticReportExportRequest
            .Create(items, labels)
            .WithTotalItemCount(Collection.Count)
            .ForDocument(string.IsNullOrWhiteSpace(TargetDocumentTitle) ? null : TargetDocumentTitle)
            .WithFilters(
                string.IsNullOrWhiteSpace(SearchField) ? null : SearchField,
                SeverityFilters
                    .OfType<DiagnosticSeverityFilterViewModel>()
                    .Where(filter => filter.IsActive)
                    .Select(filter => filter.Value.ToString())
                    .ToArray(),
                Filters
                    .Where(filter => filter.IsActive)
                    .Select(filter => filter is FilterViewModel<DiagnosticReportItemViewModel, bool> state
                        && state.Value
                        ? "Obsolete"
                        : "Actual")
                    .ToArray())
            .WithEnvironment(
                _applicationEnvironment.RevitVersion,
                _applicationEnvironment.RevitBuild,
                _applicationEnvironment.AddInVersion,
                DateTimeOffset.Now);
        DiagnosticReportExportResult result = _exportService.Export(request);
        if (result.Completed && result.Extension is not null)
            _activityStream.Publish(new DiagnosticReportExportedActivity(result.Extension));
        if (result is { Completed: true, FilePath: not null }
            && _reportExportSettings.CurrentValue.OpenAfterExport)
        {
            _shellLauncher.OpenReport(result.FilePath);
        }
    }

    #endregion
}

