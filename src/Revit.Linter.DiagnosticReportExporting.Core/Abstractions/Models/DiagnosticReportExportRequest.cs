namespace Revit.Linter.DiagnosticReportExporting.Abstractions.Models;

/// <summary>
/// Everything the export orchestration needs to write a report file.
/// </summary>
/// <param name="Items">The filtered findings to export.</param>
/// <param name="TotalItemCount">The number of rows before filtering.</param>
/// <param name="TargetDocumentTitle">The exported document title, or <see langword="null"/> for every document.</param>
/// <param name="SearchText">The search text, or <see langword="null"/> when the search box is empty.</param>
/// <param name="Severities">The active severity names.</param>
/// <param name="States">The active row states.</param>
/// <param name="Labels">The cultures and localized texts the report is rendered with.</param>
/// <param name="RevitVersion">The running Revit version number.</param>
/// <param name="RevitBuild">The running Revit build number.</param>
/// <param name="AddInVersion">The add-in version the report is exported from.</param>
/// <param name="ExportedAt">The moment recorded in the metadata and the suggested file name.</param>
public sealed record DiagnosticReportExportRequest(
    IReadOnlyList<DiagnosticReportExportItem> Items,
    int TotalItemCount,
    string? TargetDocumentTitle,
    string? SearchText,
    IReadOnlyList<string> Severities,
    IReadOnlyList<string> States,
    DiagnosticReportExportLabels Labels,
    string RevitVersion,
    string RevitBuild,
    string AddInVersion,
    DateTimeOffset ExportedAt)
{
    /// <summary>Creates a request with the items, labels and unfiltered defaults; chain the methods to refine it.</summary>
    /// <param name="items">The filtered findings to export.</param>
    /// <param name="labels">The cultures and localized texts the report is rendered with.</param>
    /// <returns>The request with every item counted, no filters and empty environment metadata.</returns>
    public static DiagnosticReportExportRequest Create(
        IReadOnlyList<DiagnosticReportExportItem> items,
        DiagnosticReportExportLabels labels)
    {
        if (items is null) throw new ArgumentNullException(nameof(items));
        if (labels is null) throw new ArgumentNullException(nameof(labels));
        return new(
            items,
            items.Count,
            null,
            null,
            [],
            [],
            labels,
            string.Empty,
            string.Empty,
            string.Empty,
            DateTimeOffset.Now);
    }

    /// <summary>Returns a copy with the number of rows before filtering.</summary>
    /// <param name="totalItemCount">The number of rows before filtering.</param>
    /// <returns>The request with the total item count.</returns>
    public DiagnosticReportExportRequest WithTotalItemCount(int totalItemCount) =>
        this with { TotalItemCount = totalItemCount };

    /// <summary>Returns a copy limited to one target document.</summary>
    /// <param name="targetDocumentTitle">The exported document title, or <see langword="null"/> for every document.</param>
    /// <returns>The request for the document.</returns>
    public DiagnosticReportExportRequest ForDocument(string? targetDocumentTitle) =>
        this with { TargetDocumentTitle = targetDocumentTitle };

    /// <summary>Returns a copy with the active search text and row filters.</summary>
    /// <param name="searchText">The search text, or <see langword="null"/> when the search box is empty.</param>
    /// <param name="severities">The active severity names.</param>
    /// <param name="states">The active row states.</param>
    /// <returns>The request with the filters.</returns>
    public DiagnosticReportExportRequest WithFilters(
        string? searchText,
        IReadOnlyList<string> severities,
        IReadOnlyList<string> states) =>
        this with
        {
            SearchText = searchText,
            Severities = severities,
            States = states,
        };

    /// <summary>Returns a copy with the Revit, add-in and timestamp metadata.</summary>
    /// <param name="revitVersion">The running Revit version number.</param>
    /// <param name="revitBuild">The running Revit build number.</param>
    /// <param name="addInVersion">The add-in version the report is exported from.</param>
    /// <param name="exportedAt">The moment recorded in the metadata and the suggested file name.</param>
    /// <returns>The request with the environment metadata.</returns>
    public DiagnosticReportExportRequest WithEnvironment(
        string revitVersion,
        string revitBuild,
        string addInVersion,
        DateTimeOffset exportedAt) =>
        this with
        {
            RevitVersion = revitVersion,
            RevitBuild = revitBuild,
            AddInVersion = addInVersion,
            ExportedAt = exportedAt,
        };
}
