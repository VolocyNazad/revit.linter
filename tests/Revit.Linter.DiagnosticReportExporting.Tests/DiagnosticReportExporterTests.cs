using System.Globalization;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;
using Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;
using Revit.Linter.Testing;

namespace Revit.Linter.DiagnosticReportExporting.Tests;

/// <summary>
/// Pins the exported report formats with snapshots. JSON and YAML are a versioned contract for external
/// tools, so an unintended change must show up as a snapshot difference.
/// </summary>
public sealed class DiagnosticReportExporterTests : IDisposable
{
    private const string SnapshotDirectory = "tests/Revit.Linter.DiagnosticReportExporting.Tests/Snapshots";

    private readonly string _outputDirectory = Path.Combine(
        Path.GetTempPath(), nameof(DiagnosticReportExporterTests), Guid.NewGuid().ToString("N"));

    public DiagnosticReportExporterTests() => Directory.CreateDirectory(_outputDirectory);

    public void Dispose() => Directory.Delete(_outputDirectory, recursive: true);

    [Fact]
    public void Csv_export_escapes_delimiters_quotes_and_line_breaks()
    {
        string path = Export(new CsvDiagnosticReportExporter(), CreateLabels(listSeparator: ","), CreateDocument());

        Verify("csv", File.ReadAllText(path));
    }

    [Fact]
    public void Csv_export_uses_the_culture_list_separator()
    {
        string path = Export(new CsvDiagnosticReportExporter(), CreateLabels(listSeparator: ";"), CreateDocument());

        Verify("csv", File.ReadAllText(path));
    }

    [Fact]
    public void Csv_export_starts_with_a_byte_order_mark()
    {
        string path = Export(new CsvDiagnosticReportExporter(), CreateLabels(listSeparator: ","), CreateDocument());

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(path).Take(3));
    }

    [Fact]
    public void Json_export_writes_the_versioned_document()
    {
        string path = Export(new JsonDiagnosticReportExporter(), CreateLabels(), CreateDocument());

        Verify("json", File.ReadAllText(path));
    }

    [Fact]
    public void Yaml_export_writes_the_versioned_document()
    {
        string path = Export(new YamlDiagnosticReportExporter(), CreateLabels(), CreateDocument());

        Verify("yaml", File.ReadAllText(path));
    }

    [Fact]
    public void Html_export_writes_summary_and_details()
    {
        string path = Export(new HtmlDiagnosticReportExporter(), CreateLabels(), CreateDocument());

        Verify("html", File.ReadAllText(path));
    }

    [Fact]
    public void Html_export_states_that_there_are_no_results()
    {
        string path = Export(new HtmlDiagnosticReportExporter(), CreateLabels(), CreateDocument(withItems: false));

        Verify("html", File.ReadAllText(path));
    }

    [Fact]
    public void Csv_export_marks_ignored_findings()
    {
        string path = Export(new CsvDiagnosticReportExporter(), CreateLabels(), CreateIgnoredDocument());

        string text = File.ReadAllText(path);
        Assert.Contains("Tags,Ignored", text);
        Assert.Contains("Project,Ignored\n", text.Replace("\r\n", "\n"));
    }

    [Fact]
    public void Json_export_marks_ignored_findings_and_records_their_inclusion()
    {
        string path = Export(new JsonDiagnosticReportExporter(), CreateLabels(), CreateIgnoredDocument());

        string text = File.ReadAllText(path);
        Assert.Contains("\"includeIgnored\": true", text);
        Assert.Contains("\"isIgnored\": true", text);
    }

    [Fact]
    public void Yaml_export_marks_ignored_findings_and_records_their_inclusion()
    {
        string path = Export(new YamlDiagnosticReportExporter(), CreateLabels(), CreateIgnoredDocument());

        string text = File.ReadAllText(path);
        Assert.Contains("includeIgnored: true", text);
        Assert.Contains("isIgnored: true", text);
    }

    [Fact]
    public void Html_export_marks_ignored_findings()
    {
        string path = Export(new HtmlDiagnosticReportExporter(), CreateLabels(), CreateIgnoredDocument());

        string text = File.ReadAllText(path);
        Assert.Contains("data-ignored=\"true\"", text);
        Assert.Contains("<span class=\"ignored-badge\">Ignored</span>", text);
    }

    [Fact]
    public void Writer_saves_the_report_to_the_requested_path()
    {
        var writer = new DiagnosticReportExportWriter(
        [
            new CsvDiagnosticReportExporter(),
            new JsonDiagnosticReportExporter(),
            new YamlDiagnosticReportExporter(),
            new HtmlDiagnosticReportExporter()
        ]);
        string path = Path.Combine(_outputDirectory, "report.json");

        DiagnosticReportExportResult result = writer.Write(CreateExportRequest(), path);

        Assert.True(result.Completed);
        Assert.Equal(path, result.FilePath);
        Assert.Equal(".json", result.Extension);
        Assert.Contains("\"schemaVersion\": \"1.2\"", File.ReadAllText(path));
    }

    private static void Verify(
        string extension,
        string actual,
        [System.Runtime.CompilerServices.CallerMemberName] string testName = "") =>
        Snapshot.Match(SnapshotDirectory, nameof(DiagnosticReportExporterTests), extension, actual, testName);

    private string Export(
        IDiagnosticReportExporter exporter,
        DiagnosticReportExportLabels labels,
        DiagnosticReportExportDocument document)
    {
        string path = Path.Combine(_outputDirectory, "report" + exporter.Extension);
        exporter.Export(path, labels, document);
        return path;
    }

    private static DiagnosticReportExportRequest CreateExportRequest() => new(
        [
            new DiagnosticReportExportItem(
                "Error", "Error", "ELM002", "Wall", "Project A",
                new DateTimeOffset(2026, 10, 1, 9, 30, 0, TimeSpan.FromHours(5)),
                false, null, false, "101", [], ["Project"])
        ],
        TotalItemCount: 1,
        TargetDocumentTitle: "Project A",
        SearchText: null,
        Severities: ["Error"],
        States: ["Active"],
        Labels: CreateLabels(),
        RevitVersion: "2025",
        RevitBuild: "25.0.2.419",
        AddInVersion: "1.8.0",
        ExportedAt: new DateTimeOffset(2026, 10, 1, 10, 0, 0, TimeSpan.FromHours(5)));

    private static DiagnosticReportExportLabels CreateLabels(string listSeparator = ",")
    {
        // The invariant culture keeps date and number text identical on .NET Framework and .NET,
        // whose regional data differ.
        CultureInfo culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.TextInfo.ListSeparator = listSeparator;
        return new()
        {
            Culture = culture,
            UiCulture = new CultureInfo("en"),
            SeverityHeader = "Severity",
            CodeHeader = "Code",
            MessageHeader = "Message",
            DocumentHeader = "Document",
            CreatedHeader = "Created",
            TagsHeader = "Tags",
            IgnoredHeader = "Ignored",
            IgnoredText = "Ignored",
            ReportTitle = "Diagnostic report",
            GeneratedLabel = "Generated",
            TotalLabel = "Total",
            SummaryByCodeTitle = "Summary by code",
            CountHeader = "Count",
            DetailsTitle = "Details",
            NoResultsText = "No results",
            ErrorText = "Errors",
            WarningText = "Warnings",
            MessageText = "Messages",
            AllDocumentsText = "All documents",
            SearchLabel = "Search",
            SearchPlaceholder = "Search code, message, document or tag",
            SeverityFilterLabel = "Severity",
            CodeFilterLabel = "Code",
            DocumentFilterLabel = "Document",
            TagFilterLabel = "Tag",
            GroupByLabel = "Group by",
            GroupNoneText = "No grouping",
            AllText = "All",
            ClearFiltersText = "Clear filters",
            ResetColumnWidthsText = "Reset widths",
                FilteredCountFormat = "{0} of {1} findings"
        };
    }

    private static DiagnosticReportExportDocument CreateDocument(bool withItems = true)
    {
        TimeSpan offset = TimeSpan.FromHours(5);
        DiagnosticReportExportItem[] items = withItems
            ?
            [
                new(
                    "Error", "Error", "ELM002", "Wall \"W-1\", level 1\nsecond line", "Project A",
                    new DateTimeOffset(2026, 10, 1, 9, 30, 0, offset),
                    false, null, false, "101", ["201", "202"], ["Project", "Family"]),
                new(
                    "Warning", "Warning", "ELM001", "Plain message; with semicolon", "Project A",
                    new DateTimeOffset(2026, 10, 1, 9, 31, 5, offset),
                    true, "Use ELM002", false, null, [], ["Project"]),
                new(
                    "Warning", "Warning", "ELM001", "Another", "Project A",
                    new DateTimeOffset(2026, 10, 1, 9, 32, 0, offset),
                    false, null, false, "102", [], [])
            ]
            : [];

        return new DiagnosticReportExportDocument(
            "1.2",
            new DiagnosticReportExportMetadata(
                new DateTimeOffset(2026, 10, 1, 10, 0, 0, offset),
                "2025",
                "25.0.2.419",
                "1.8.0",
                "Project A",
                "Document",
                new DiagnosticReportExportFilters(null, ["Error", "Warning"], ["Active"]),
                TotalItemCount: 5,
                ExportedItemCount: items.Length),
            items);
    }

    private static DiagnosticReportExportDocument CreateIgnoredDocument()
    {
        TimeSpan offset = TimeSpan.FromHours(5);
        DiagnosticReportExportItem item = new(
            "Warning", "Warning", "ELM001", "Ignored wall", "Project A",
            new DateTimeOffset(2026, 10, 1, 9, 31, 5, offset),
            false, null, true, "102", [], ["Project"]);
        return new DiagnosticReportExportDocument(
            "1.2",
            new DiagnosticReportExportMetadata(
                new DateTimeOffset(2026, 10, 1, 10, 0, 0, offset),
                "2025",
                "25.0.2.419",
                "1.8.0",
                "Project A",
                "Document",
                new DiagnosticReportExportFilters(null, [], ["Active"], IncludeIgnored: true),
                TotalItemCount: 1,
                ExportedItemCount: 1),
            [item]);
    }
}
