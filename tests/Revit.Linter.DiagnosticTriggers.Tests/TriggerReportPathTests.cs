using Revit.Linter.DiagnosticTriggers.Services;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerReportPathTests
{
    [Fact]
    public void Template_expands_documents_document_and_date_tokens()
    {
        string path = TriggerReportPath.Expand(
            "%DOCUMENTS%/Revit Linter/reports/{doc}-%Y-%m-%d.html",
            @"C:\Users\User\Documents",
            "Project: One",
            new DateTimeOffset(new DateTime(2026, 3, 9, 18, 5, 0, DateTimeKind.Unspecified), TimeSpan.FromHours(3)),
            format: null);

        Assert.Equal(
            Path.Combine(@"C:\Users\User\Documents", "Revit Linter", "reports", "Project_ One-2026-03-09.html"),
            path);
    }

    [Fact]
    public void Format_overrides_the_template_extension()
    {
        string path = TriggerReportPath.Expand(
            "%DOCUMENTS%/report.txt",
            @"C:\Users\User\Documents",
            "Project",
            DateTimeOffset.Now,
            "json");

        Assert.EndsWith(".json", path, StringComparison.Ordinal);
    }

    [Fact]
    public void Existing_file_gets_a_numeric_suffix()
    {
        HashSet<string> existing = ["C:\\reports\\Project.html", "C:\\reports\\Project-2.html"];

        string path = TriggerReportPath.MakeUnique("C:\\reports\\Project.html", existing.Contains);

        Assert.Equal("C:\\reports\\Project-3.html", path);
    }

    [Fact]
    public void Missing_file_keeps_its_path()
    {
        string path = TriggerReportPath.MakeUnique("C:\\reports\\Project.html", _ => false);

        Assert.Equal("C:\\reports\\Project.html", path);
    }

    [Fact]
    public void Template_expands_document_date_and_default_extension_and_sanitizes_the_title()
    {
        DateTimeOffset timestamp = new(
            new DateTime(2026, 3, 9, 18, 5, 0, DateTimeKind.Unspecified), TimeSpan.FromHours(3));

        string path = TriggerReportPath.Expand(
            "%DOCUMENTS%/{document}-{date}",
            @"C:\Users\User\Documents",
            "Project: One",
            timestamp,
            format: null);

        Assert.Equal(
            Path.Combine(@"C:\Users\User\Documents", "Project_ One-2026-03-09.html"),
            path);
    }
}
