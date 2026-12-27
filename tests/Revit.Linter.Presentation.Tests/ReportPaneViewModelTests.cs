using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.Presentation.ViewModels;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the shared report pane state: the document filter, the row age clock and the rename of rows
/// after a save under another name. A rename refreshes the rows once even when it also moves the
/// document filter to the new title.
/// </summary>
public sealed class ReportPaneViewModelTests
{
    [Fact]
    public void Setting_the_document_filter_refreshes_the_rows_once()
    {
        TestReportPaneViewModel pane = new(CreateTableStateService());

        pane.TargetDocumentTitle = "Project A";

        Assert.Equal(1, pane.RefreshCount);
    }

    [Fact]
    public void Renaming_a_saved_document_updates_rows_and_filter_with_one_refresh()
    {
        TestReportPaneViewModel pane = new(CreateTableStateService())
        {
            TargetDocumentTitle = "Old name",
        };
        pane.Row = CreateRow("Old name");
        TestRow otherRow = CreateRow("Other name");
        pane.ResetRefreshCount();

        bool renamed = pane.Rename("Old name", "New name", [pane.Row, otherRow]);

        Assert.True(renamed);
        Assert.Equal("New name", pane.Row.DocumentTitle);
        Assert.Equal("Other name", otherRow.DocumentTitle);
        Assert.Equal("New name", pane.TargetDocumentTitle);
        Assert.Equal(1, pane.RefreshCount);
        Assert.Equal(("Old name", "New name", true), pane.LastRenamed);
    }

    [Fact]
    public void Renaming_a_document_without_matching_rows_still_moves_the_filter_once()
    {
        TestReportPaneViewModel pane = new(CreateTableStateService())
        {
            TargetDocumentTitle = "Old name",
        };
        TestRow otherRow = CreateRow("Other name");
        pane.ResetRefreshCount();

        bool renamed = pane.Rename("Old name", "New name", [otherRow]);

        Assert.False(renamed);
        Assert.Equal("New name", pane.TargetDocumentTitle);
        Assert.Equal(1, pane.RefreshCount);
        Assert.Equal(("Old name", "New name", false), pane.LastRenamed);
    }

    [Fact]
    public void Renaming_without_a_title_change_does_nothing()
    {
        TestReportPaneViewModel pane = new(CreateTableStateService());
        TestRow row = CreateRow("Project A");
        pane.ResetRefreshCount();

        bool sameTitle = pane.Rename("Project A", "Project A", [row]);
        bool missingTitle = pane.Rename(null, "Project B", [row]);

        Assert.False(sameTitle);
        Assert.False(missingTitle);
        Assert.Equal(0, pane.RefreshCount);
        Assert.Null(pane.LastRenamed);
    }

    private static TestRow CreateRow(string documentTitle) => new()
    {
        Code = "SHRD001",
        DocumentTitle = documentTitle,
        Template = "{elementId}",
        Args = [],
        Created = DateTime.Now,
        ShowElementToolTipFormat = "{0}",
        ExpandListToolTip = "{0}",
    };

    private static TableStateService CreateTableStateService()
        => new(new TestValueStore<TableStateSettings>());

    private sealed class TestReportPaneViewModel : ReportPaneViewModel<TestRow>
    {
        public TestReportPaneViewModel(ITableStateService tableState)
            : base(new SilentRevitEventSource(), tableState, TableColumnIds.DiagnosticReport)
        {
        }

        public int RefreshCount { get; private set; }

        public (string OldTitle, string NewTitle, bool Renamed)? LastRenamed { get; private set; }

        public TestRow Row { get; set; } = null!;

        public void ResetRefreshCount() => RefreshCount = 0;

        public bool Rename(string? oldTitle, string? newTitle, IEnumerable<TestRow> rows) =>
            RenameRowsForSavedDocument(oldTitle, newTitle, rows);

        protected override void RefreshRows() => RefreshCount++;

        protected override void OnResetView()
        {
        }

        protected override void OnSearchChanged()
        {
        }

        protected override void OnRevitChanged(RevitEventType revitEventType)
        {
        }

        protected override void OnDocumentRenamed(string oldTitle, string newTitle, bool renamed) =>
            LastRenamed = (oldTitle, newTitle, renamed);
    }

    private sealed class TestRow : ReportRowViewModel;
}
