using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Verifies the shared filter-group match used by the list panes: a row passes while an active filter
/// accepts it, and a group without filters filters nothing.
/// </summary>
public sealed class DiagnosticFilterMatcherTests
{
    [Fact]
    public void An_empty_group_lets_every_row_through()
    {
        Assert.True(DiagnosticFilterMatcher.Matches([], new Row(1)));
    }

    [Fact]
    public void A_row_passes_while_an_active_filter_accepts_it()
    {
        IDiagnosticFilter<Row>[] filters = [CreateFilter(1, isActive: true)];

        Assert.True(DiagnosticFilterMatcher.Matches(filters, new Row(1)));
    }

    [Fact]
    public void A_row_is_hidden_when_no_active_filter_accepts_it()
    {
        IDiagnosticFilter<Row>[] filters = [CreateFilter(1, isActive: true)];

        Assert.False(DiagnosticFilterMatcher.Matches(filters, new Row(2)));
    }

    [Fact]
    public void An_inactive_filter_accepts_nothing()
    {
        IDiagnosticFilter<Row>[] filters = [CreateFilter(1, isActive: false)];

        Assert.False(DiagnosticFilterMatcher.Matches(filters, new Row(1)));
    }

    private static IDiagnosticFilter<Row> CreateFilter(int value, bool isActive) =>
        new FilterViewModel<Row, int>(
            isActive,
            value,
            0,
            row => row.Value == value,
            () => value.ToString(),
            key: value.ToString());

    private sealed record Row(int Value);
}
