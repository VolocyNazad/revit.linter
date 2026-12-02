using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.ViewModels;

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

        Assert.True(viewModel.SelectFiles());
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

        Assert.True(viewModel.SelectFiles());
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

        Assert.True(viewModel.SelectFiles());
        await viewModel.RunAsync();

        Assert.All(viewModel.Files, file => Assert.Equal(BatchCheckFileStatus.Skipped, file.Status));
        Assert.All(viewModel.Files, file => Assert.NotEmpty(file.StatusText));
        Assert.Null(export.Request);
    }

    [Fact]
    public void A_cancelled_file_dialog_selects_nothing()
    {
        BatchCheckViewModel viewModel = Create(new FakeRunner([]), new RecordingExportService(), []);

        Assert.False(viewModel.SelectFiles());
        Assert.Empty(viewModel.Files);
        Assert.False(viewModel.CanSaveReport);
    }

    private static BatchCheckViewModel Create(
        IBatchCheckRunner runner,
        RecordingExportService export,
        string[] files,
        bool featuresEnabled = true)
        => new(
            new FakePreviewFeaturesMode(featuresEnabled),
            new FakePreviewMode(isEnabled: false),
            runner,
            new FixedFamilyFileDialog(files),
            export,
            new EmptyCatalog(),
            new FakeConfirmationDialog(),
            new FakeReportEnvironment(),
            new FakeDialog(),
            new InlineDispatcher(),
            NullLogger<BatchCheckViewModel>.Instance);
}
