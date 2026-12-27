using Revit.Linter.SizeTableDiagnostics.Diagnostics.SizeTables;

namespace Revit.Linter.SizeTableDiagnostics.Tests;

public sealed class SizeLookupFormulaParserTests
{
    [Fact]
    public void Parses_literal_table_and_column()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(\"Sizes\", \"Length\", 0 mm, Length)", "L");

        Assert.Single(calls);
        Assert.Equal("L", calls[0].FormulaParameterName);
        Assert.Equal("Sizes", calls[0].Table.Literal);
        Assert.Equal("Length", calls[0].Column.Literal);
    }

    [Fact]
    public void Parses_parameter_table_and_column()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(TableName, Header, 0 mm, Length)", "L");

        Assert.Single(calls);
        Assert.Equal("TableName", calls[0].Table.ParameterName);
        Assert.Equal("Header", calls[0].Column.ParameterName);
    }

    [Fact]
    public void Parses_bracketed_parameter_names()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup([Table Name], [Column Name], 0 mm, Length)", "L");

        Assert.Single(calls);
        Assert.Equal("Table Name", calls[0].Table.ParameterName);
        Assert.Equal("Column Name", calls[0].Column.ParameterName);
    }

    [Fact]
    public void Parses_nested_calls()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(\"Sizes\", \"Length\", size_lookup(\"Other\", \"Width\", 0 mm, Length), Length)",
            "L");

        Assert.Equal(2, calls.Count);
        Assert.Equal("Sizes", calls[0].Table.Literal);
        Assert.Equal("Other", calls[1].Table.Literal);
    }

    [Fact]
    public void Ignores_function_name_inside_a_string()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(\"Sizes\", \"Length\", \"size_lookup(Fake, X)\", Length)", "L");

        Assert.Single(calls);
        Assert.Equal("Sizes", calls[0].Table.Literal);
    }

    [Fact]
    public void Leaves_expression_arguments_unresolved()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(if(Length > 0 mm, \"A\", \"B\"), \"Length\", 0 mm, Length)", "L");

        Assert.Single(calls);
        Assert.False(calls[0].Table.IsResolved);
        Assert.Equal("Length", calls[0].Column.Literal);
    }

    [Fact]
    public void Keeps_a_call_with_two_expression_arguments()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(if(Length > 0 mm, \"A\", \"B\"), if(Length > 0 mm, \"X\", \"Y\"), 0 mm, Length)",
            "L");

        Assert.Single(calls);
        Assert.False(calls[0].Table.IsResolved);
        Assert.False(calls[0].Column.IsResolved);
    }

    [Fact]
    public void Parses_several_calls()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(\"A\", \"X\", 0 mm, L) + size_lookup(\"B\", \"Y\", 0 mm, L)", "L");

        Assert.Equal(2, calls.Count);
        Assert.Equal("A", calls[0].Table.Literal);
        Assert.Equal("B", calls[1].Table.Literal);
    }

    [Fact]
    public void Unescapes_quotes_in_a_literal()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(\"3/4\"\" Valve\", \"Length\", 0 mm, L)", "L");

        Assert.Single(calls);
        Assert.Equal("3/4\" Valve", calls[0].Table.Literal);
    }

    [Fact]
    public void Keeps_an_empty_literal()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup(\"\", \"\", 0 mm, L)", "L");

        Assert.Single(calls);
        Assert.Equal(string.Empty, calls[0].Table.Literal);
        Assert.Equal(string.Empty, calls[0].Column.Literal);
    }

    [Fact]
    public void Ignores_a_longer_identifier()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "my_size_lookup(\"Sizes\", \"Length\", 0 mm, L)", "L");

        Assert.Empty(calls);
    }

    [Fact]
    public void Allows_whitespace_before_the_parenthesis()
    {
        IReadOnlyList<SizeLookupCall> calls = SizeLookupFormulaParser.Parse(
            "size_lookup (\"Sizes\", \"Length\", 0 mm, L)", "L");

        Assert.Single(calls);
        Assert.Equal("Sizes", calls[0].Table.Literal);
    }
}
