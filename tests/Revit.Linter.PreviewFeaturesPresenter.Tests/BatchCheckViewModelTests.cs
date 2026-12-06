using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.Presentation.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.ViewModels;
using Revit.Linter.Testing;

namespace Revit.Linter.PreviewFeaturesPresenter.Tests;

/// <summary>
/// Covers the batch-check window model: the rows it shows, the summary it builds and the single report
/// request it hands to the exporter.
/// </summary>
public sealed class BatchCheckViewModelTests
{
    private static readonly string Door = Path.Combine(Path.GetTempPath(), "Door.rfa");
    private static readonly string Window = Path.Combine(Path.GetTempPath(), "Window.rfa");

    [Fact]
    public async Task Completed_and_failed_files_become_report_rows()
    {
        var finding = new BatchCheckFinding(
            "DOC002",
            DiagnosticSeverity.Warning,
            "The family has no types.",
            DateTime.Now,
            false,
            null,
            "42",
            ["7"],
            ["Family"]);
        var failure = new BatchCheckFinding(
            "BATCH",
            DiagnosticSeverity.Error,
            "The file could not be checked: The file is broken.",
            DateTime.Now,
            false,
            null,
            null,
            [],
            []);
        var runner = new FakeRunner(
        [
            new BatchCheckFileResult(Door, BatchCheckFileStatus.Completed, "Door", [finding], BatchCheckSkipReason.None, null),
            new BatchCheckFileResult(Window, BatchCheckFileStatus.Failed, "Window", [failure], BatchCheckSkipReason.None, "The file is broken."),
        ]);
        var export = new RecordingExportService();
        BatchCheckViewModel viewModel = Create(runner, export, [Door, Window]);

        viewModel.AddFilesCommand.Execute(null);
        Assert.Equal(2, viewModel.Files.Count);

        await viewModel.RunAsync();

        Assert.Equal(BatchCheckFileStatus.Completed, viewModel.Files[0].Status);
        Assert.Equal(BatchCheckFileStatus.Failed, viewModel.Files[1].Status);
        Assert.NotEmpty(viewModel.SummaryText);
        Assert.NotEmpty(viewModel.ExportText);

        Assert.NotNull(export.Request);
        Assert.Equal(2, export.Request.Items.Count);
        DiagnosticReportExportItem first = export.Request.Items[0];
        Assert.Equal("DOC002", first.Code);
        Assert.Equal("The family has no types.", first.Message);
        Assert.Equal("Door", first.Document);
        Assert.Equal("42", first.TargetElementId);
        Assert.Equal("Family", Assert.Single(first.Tags));
        Assert.Equal("7", Assert.Single(first.DependencyElementIds));
        Assert.Equal("BATCH", export.Request.Items[1].Code);
        Assert.False(string.IsNullOrWhiteSpace(export.Request.TargetDocumentTitle));
    }

    [Fact]
    public async Task Nothing_runs_while_the_preview_feature_mode_is_off()
    {
        var runner = new FakeRunner(
        [
            new BatchCheckFileResult(Door, BatchCheckFileStatus.Completed, "Door", [], BatchCheckSkipReason.None, null),
        ]);
        var export = new RecordingExportService();
        BatchCheckViewModel viewModel = Create(runner, export, [Door], featuresEnabled: false);

        viewModel.AddFilesCommand.Execute(null);
        await viewModel.RunAsync();

        Assert.Equal(BatchCheckFileStatus.Pending, viewModel.Files[0].Status);
        Assert.Null(export.Request);
    }

    [Fact]
    public async Task A_cancelled_batch_reports_no_files_and_saves_nothing()
    {
        var runner = new FakeRunner([], new OperationCanceledException());
        var export = new RecordingExportService();
        BatchCheckViewModel viewModel = Create(runner, export, [Door, Window]);

        viewModel.AddFilesCommand.Execute(null);
        await viewModel.RunAsync();

        Assert.All(viewModel.Files, file => Assert.Equal(BatchCheckFileStatus.Skipped, file.Status));
        Assert.All(viewModel.Files, file => Assert.NotEmpty(file.StatusText));
        Assert.Null(export.Request);
    }

    [Fact]
    public void An_empty_file_dialog_adds_nothing()
    {
        BatchCheckViewModel viewModel = Create(new FakeRunner([]), new RecordingExportService(), []);

        viewModel.AddFilesCommand.Execute(null);

        Assert.Empty(viewModel.Files);
        Assert.False(viewModel.CanSaveReport);
    }

    [Fact]
    public async Task Adding_a_folder_adds_its_family_files()
    {
        string folder = Path.Combine(Path.GetTempPath(), "revit-linter-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            // The test project also targets .NET Framework, which has no asynchronous file write.
#pragma warning disable S6966
            File.WriteAllText(Path.Combine(folder, "Door.rfa"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "Window.RFA"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "Note.txt"), string.Empty);
#pragma warning restore S6966
            BatchCheckViewModel viewModel = Create(
                new FakeRunner([]), new RecordingExportService(), [], folders: [folder]);

            await viewModel.AddFolderCommand.ExecuteAsync(null);

            Assert.Equal(2, viewModel.Files.Count);
            Assert.NotEmpty(viewModel.SummaryText);
            Assert.Contains("2", viewModel.SourcesText);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Two_files_with_the_same_name_show_their_folder()
    {
        string first = Path.Combine(Path.GetTempPath(), "A", "Door.rfa");
        string second = Path.Combine(Path.GetTempPath(), "B", "Door.rfa");
        BatchCheckViewModel viewModel = Create(
            new FakeRunner([]), new RecordingExportService(), [first, second]);

        viewModel.AddFilesCommand.Execute(null);

        Assert.Equal(2, viewModel.Files.Count);
        Assert.NotEqual(viewModel.Files[0].DisplayName, viewModel.Files[1].DisplayName);
    }

    [Fact]
    public async Task Two_families_with_the_same_title_get_their_path_in_the_report()
    {
        string first = Path.Combine(Path.GetTempPath(), "A", "Door.rfa");
        string second = Path.Combine(Path.GetTempPath(), "B", "Door-copy.rfa");
        var firstFinding = new BatchCheckFinding(
            "DOC001", DiagnosticSeverity.Warning, "First", DateTime.Now, false, null, null, [], []);
        var secondFinding = new BatchCheckFinding(
            "DOC001", DiagnosticSeverity.Warning, "Second", DateTime.Now, false, null, null, [], []);
        var runner = new FakeRunner(
        [
            new BatchCheckFileResult(first, BatchCheckFileStatus.Completed, "Door", [firstFinding], BatchCheckSkipReason.None, null),
            new BatchCheckFileResult(second, BatchCheckFileStatus.Completed, "Door", [secondFinding], BatchCheckSkipReason.None, null),
        ]);
        var export = new RecordingExportService();
        BatchCheckViewModel viewModel = Create(runner, export, [first, second]);

        viewModel.AddFilesCommand.Execute(null);
        await viewModel.RunAsync();

        Assert.NotNull(export.Request);
        Assert.Equal(2, export.Request.Items.Count);
        Assert.NotEqual(export.Request.Items[0].Document, export.Request.Items[1].Document);
        Assert.Contains(first, export.Request.Items[0].Document);
        Assert.Contains(second, export.Request.Items[1].Document);
    }

    [Fact]
    public async Task Report_opens_after_export_when_the_setting_is_on()
    {
        var shell = new FakeShellLauncher();
        var runner = new FakeRunner(
        [
            new BatchCheckFileResult(Door, BatchCheckFileStatus.Completed, "Door", [], BatchCheckSkipReason.None, null),
        ]);
        BatchCheckViewModel viewModel = Create(
            runner,
            new RecordingExportService(),
            [Door],
            shellLauncher: shell,
            reportSettings: new ReportExportSettings { OpenAfterExport = true });

        viewModel.AddFilesCommand.Execute(null);
        await viewModel.RunAsync();

        Assert.Contains(shell.OpenedReports, path => path.EndsWith("report.html", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Report_does_not_open_after_export_when_the_setting_is_off()
    {
        var shell = new FakeShellLauncher();
        var runner = new FakeRunner(
        [
            new BatchCheckFileResult(Door, BatchCheckFileStatus.Completed, "Door", [], BatchCheckSkipReason.None, null),
        ]);
        BatchCheckViewModel viewModel = Create(
            runner,
            new RecordingExportService(),
            [Door],
            shellLauncher: shell,
            reportSettings: new ReportExportSettings { OpenAfterExport = false });

        viewModel.AddFilesCommand.Execute(null);
        await viewModel.RunAsync();

        Assert.Empty(shell.OpenedReports);
    }

    private static BatchCheckViewModel Create(
        IBatchCheckRunner runner,
        RecordingExportService export,
        string[] files,
        bool featuresEnabled = true,
        string[]? folders = null,
        ReportExportSettings? reportSettings = null,
        FakeShellLauncher? shellLauncher = null)
        => new(
            new FakePreviewFeaturesMode(featuresEnabled),
            new FakePreviewMode(isEnabled: false),
            runner,
            new FixedFamilyFileDialog(files) { Folders = folders ?? [] },
            export,
            shellLauncher ?? new FakeShellLauncher(),
            new TestReportExportSettingsStore(reportSettings),
            new EmptyCatalog(),
            new FakeConfirmationDialog(),
            new FakeReportEnvironment(),
            new FakeDialog(),
            new InlineDispatcher(),
            NullLogger<BatchCheckViewModel>.Instance);
}
