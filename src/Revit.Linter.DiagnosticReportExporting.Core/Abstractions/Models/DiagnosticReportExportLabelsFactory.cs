using System.Globalization;

namespace Revit.Linter.DiagnosticReportExporting.Abstractions.Models;

/// <summary>Builds the label set shared by every exported diagnostic report.</summary>
public static class DiagnosticReportExportLabelsFactory
{
    /// <summary>Creates the labels from the shared report vocabulary and the localized severity names.</summary>
    /// <param name="getReportString">Resolves a shared report export resource key.</param>
    /// <param name="getSeverityString">Resolves a severity name.</param>
    public static DiagnosticReportExportLabels Create(
        Func<string, string> getReportString,
        Func<string, string> getSeverityString) => new()
        {
            Culture = CultureInfo.CurrentCulture,
            UiCulture = CultureInfo.CurrentUICulture,
            SeverityHeader = getReportString("report_severity_header"),
            CodeHeader = getReportString("report_code_header"),
            MessageHeader = getReportString("report_message_header"),
            DocumentHeader = getReportString("report_document_header"),
            CreatedHeader = getReportString("report_created_header"),
            TagsHeader = getReportString("report_tags_header"),
            ReportTitle = getReportString("htmlReport_title"),
            GeneratedLabel = getReportString("htmlGenerated_label"),
            TotalLabel = getReportString("htmlTotal_label"),
            SummaryByCodeTitle = getReportString("htmlSummaryByCode_title"),
            CountHeader = getReportString("htmlCount_header"),
            DetailsTitle = getReportString("htmlDetails_title"),
            NoResultsText = getReportString("htmlNoResults_text"),
            ErrorText = getSeverityString("Error"),
            WarningText = getSeverityString("Warning"),
            MessageText = getSeverityString("Message"),
            AllDocumentsText = getReportString("htmlAllDocuments_text"),
            SearchLabel = getReportString("reportSearch_label"),
            SearchPlaceholder = getReportString("reportSearch_placeholder"),
            SeverityFilterLabel = getReportString("reportSeverityFilter_label"),
            CodeFilterLabel = getReportString("reportCodeFilter_label"),
            DocumentFilterLabel = getReportString("reportDocumentFilter_label"),
            TagFilterLabel = getReportString("reportTagFilter_label"),
            GroupByLabel = getReportString("reportGroupBy_label"),
            GroupNoneText = getReportString("reportGroupNone_text"),
            AllText = getReportString("reportAll_text"),
            ClearFiltersText = getReportString("reportClearFilters_text"),
            ResetColumnWidthsText = getReportString("reportResetColumnWidths_text"),
            FilteredCountFormat = getReportString("reportFilteredCount_text"),
        };
}
