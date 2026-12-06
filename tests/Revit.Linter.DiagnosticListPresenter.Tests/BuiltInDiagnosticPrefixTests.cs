using System.Text.RegularExpressions;
using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.DiagnosticListPresenter.Tests;

/// <summary>
/// Guards the built-in code conventions: every code prefix a built-in collector declares must have an
/// explicit discipline entry, and no built-in may reuse a code the product reserves for a managed rule.
/// </summary>
public sealed class BuiltInDiagnosticPrefixTests
{
    private static readonly string[] _collectorFiles =
    [
        Path.Combine("src", "Revit.Linter.ElementDiagnostics", "ElementDiagnosticIdCollector.cs"),
        Path.Combine("src", "Revit.Linter.DocumentDiagnostics", "DocumentDiagnosticIdCollector.cs"),
        Path.Combine("src", "Revit.Linter.SizeTableDiagnostics", "SizeTableDiagnosticIdCollector.cs"),
        Path.Combine("src", "Revit.Linter.TypeCatalogDiagnostics", "TypeCatalogDiagnosticIdCollector.cs"),
    ];

    [Fact]
    public void Every_built_in_diagnostic_prefix_has_a_discipline_entry()
    {
        string[] codes = ReadBuiltInCodes();
        string[] unknown = codes
            .Where(code => !DiagnosticTags.TryGetDisciplineTag(code, out _))
            .Select(CodePrefix)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            unknown.Length == 0,
            "Add the prefix to the discipline table in DiagnosticTags.cs with its tag or an explicit "
            + $"no-discipline entry: {string.Join(", ", unknown)}.");
    }

    [Fact]
    public void No_built_in_diagnostic_uses_the_reserved_tour_code()
    {
        // The training check belongs to the managed practical-tour file. A built-in with the same code
        // would shadow it, because a configured rule never overrides a built-in check.
        Assert.DoesNotContain(ReservedDiagnosticCodes.TourCheck, ReadBuiltInCodes(), StringComparer.Ordinal);
    }

    private static string[] ReadBuiltInCodes()
    {
        string root = FindRepositoryRoot();
        Regex codePattern = new(@"Create\(""(?<code>[A-Z]+\d+)""");
        List<string> codes = [];
        foreach (string relativePath in _collectorFiles)
        {
            string content = File.ReadAllText(Path.Combine(root, relativePath));
            codes.AddRange(codePattern.Matches(content).Cast<Match>().Select(match => match.Groups["code"].Value));
        }

        Assert.NotEmpty(codes);
        return codes.ToArray();
    }

    private static string CodePrefix(string code)
    {
        int length = 0;
        while (length < code.Length && char.IsLetter(code[length])) length++;
        return code.Substring(0, length);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Revit.Linter.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root was not found.");
    }
}
