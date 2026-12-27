using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Covers the scope selection shared by the report fix and ignore actions: visible and selected rows,
/// element-based scopes and all findings, always narrowed to the check and document of the triggering finding.
/// </summary>
public sealed class ReportActionScopeSelectionTests
{
    private static readonly Row[] Rows =
    [
        new(1, "SHRD001", "Project.rvt", "11"),
        new(2, "SHRD001", "Project.rvt", "12"),
        new(3, "SHRD001", "Project.rvt", "13"),
        new(4, "SHRD001", "Project.rvt", "14"),
        new(5, "ARCH001", "Project.rvt", "15"),
        new(6, "SHRD001", "Other.rvt", "16"),
    ];

    private static readonly Row[] RelevantRows = [Rows[0], Rows[1], Rows[2], Rows[3]];

    [Fact]
    public void Visible_rows_scope_uses_only_visible_rows_of_the_same_check_and_document()
    {
        Row[] visible = [Rows[0], Rows[2], Rows[4], Rows[5], Rows[0]];

        IReadOnlyList<Row> selected = Select(ReportActionScope.VisibleRows, visibleRows: visible);

        Assert.Equal(new[] { Rows[0], Rows[2] }, selected);
    }

    [Fact]
    public void Selected_rows_scope_uses_only_selected_rows_of_the_same_check_and_document()
    {
        Row[] selectedInTable = [Rows[1], Rows[3], Rows[4], Rows[5], Rows[1]];

        IReadOnlyList<Row> selected = Select(ReportActionScope.SelectedRows, selectedRows: selectedInTable);

        Assert.Equal(new[] { Rows[1], Rows[3] }, selected);
    }

    [Fact]
    public void All_findings_scope_uses_every_row_of_the_same_check_and_document()
    {
        IReadOnlyList<Row> selected = Select(ReportActionScope.AllFindings);

        Assert.Equal(RelevantRows, selected);
    }

    [Theory]
    [InlineData(ReportActionScope.SelectedElements)]
    [InlineData(ReportActionScope.ActiveView)]
    public void Element_scopes_use_rows_whose_target_belongs_to_the_element_set(ReportActionScope scope)
    {
        IReadOnlyCollection<string> elementIds = new[] { "12", "14", "16" };

        IReadOnlyList<Row> selected = Select(scope, elementIds: elementIds);

        Assert.Equal(new[] { Rows[1], Rows[3] }, selected);
    }

    [Theory]
    [InlineData(ReportActionScope.SelectedElements)]
    [InlineData(ReportActionScope.ActiveView)]
    public void Element_scopes_ignore_rows_outside_the_table_filter_and_rows_without_a_target(
        ReportActionScope scope)
    {
        Row[] rows = [.. Rows, new(7, "SHRD001", "Project.rvt", null)];
        IReadOnlyCollection<string> elementIds = new[] { "11", "13" };

        IReadOnlyList<Row> selected = ReportActionScopeSelection.Select(
            scope,
            rows,
            visibleRows: new[] { Rows[1] },
            selectedRows: new[] { Rows[1] },
            elementIds,
            row => row.TargetId,
            IsRelevant);

        Assert.Equal(new[] { Rows[0], Rows[2] }, selected);
    }

    [Theory]
    [InlineData(ReportActionScope.SelectedElements)]
    [InlineData(ReportActionScope.ActiveView)]
    public void Element_scopes_return_nothing_when_the_element_set_is_empty_or_absent(ReportActionScope scope)
    {
        Assert.Empty(Select(scope, elementIds: []));
        Assert.Empty(Select(scope, elementIds: null));
    }

    [Fact]
    public void A_scope_without_matching_rows_returns_nothing()
    {
        IReadOnlyList<Row> visible = Select(ReportActionScope.VisibleRows, visibleRows: [Rows[4], Rows[5]]);
        IReadOnlyList<Row> selected = Select(ReportActionScope.SelectedRows, selectedRows: Array.Empty<Row>());
        IReadOnlyList<Row> elements = Select(
            ReportActionScope.SelectedElements,
            elementIds: new[] { "15", "16" });

        Assert.Empty(visible);
        Assert.Empty(selected);
        Assert.Empty(elements);
    }

    [Fact]
    public void The_same_row_is_returned_once_when_the_scope_repeats_it()
    {
        Row[] repeated = [Rows[0], Rows[0], Rows[1]];

        IReadOnlyList<Row> selected = Select(ReportActionScope.AllFindings, allRows: repeated);

        Assert.Equal(new[] { Rows[0], Rows[1] }, selected);
    }

    private static IReadOnlyList<Row> Select(
        ReportActionScope scope,
        IEnumerable<Row>? allRows = null,
        IEnumerable<Row>? visibleRows = null,
        IEnumerable<Row>? selectedRows = null,
        IReadOnlyCollection<string>? elementIds = null) =>
        ReportActionScopeSelection.Select(
            scope,
            allRows ?? Rows,
            visibleRows ?? Array.Empty<Row>(),
            selectedRows ?? Array.Empty<Row>(),
            elementIds,
            row => row.TargetId,
            IsRelevant);

    private static bool IsRelevant(Row row) =>
        string.Equals(row.Code, "SHRD001", StringComparison.Ordinal)
        && string.Equals(row.Document, "Project.rvt", StringComparison.Ordinal);

    private sealed record Row(int Id, string Code, string Document, string? TargetId);
}
