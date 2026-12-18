using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Text.RegularExpressions;
using Xunit;

namespace Revit.Linter.ElementContextMenu.Generator.Tests;

public sealed class ElementContextMenuCommandsGeneratorTests
{
    [Fact]
    public void Generates_one_file_for_every_fix_and_ignore_command_slot()
    {
        GeneratorRunResult result = RunGenerator();
        string generated = string.Join(
            Environment.NewLine,
            result.GeneratedSources.Select(source => source.SourceText.ToString()));

        Assert.Equal(384, result.GeneratedSources.Length);
        Assert.All(result.GeneratedSources, source =>
            Assert.Equal(1, CountMatches(source.SourceText.ToString(), @"public sealed class ")));
        Assert.Equal(192, CountMatches(generated, @"public sealed class ElementContextMenuFixCommand\d{3}"));
        Assert.Equal(192, CountMatches(generated, @"public sealed class ElementContextMenuIgnoreCommand\d{3}"));
        Assert.Equal(384, CountMatches(
            generated,
            @"\[global::Autodesk\.Revit\.Attributes\.Transaction\(global::Autodesk\.Revit\.Attributes\.TransactionMode\.Manual\)\]"));
        Assert.Equal(384, CountMatches(generated, @"protected override int SlotIndex => \d+;"));
    }

    [Fact]
    public void Maps_the_first_and_last_slots_to_their_command_classes()
    {
        GeneratorRunResult result = RunGenerator();
        string generated = string.Join(
            Environment.NewLine,
            result.GeneratedSources.Select(source => source.SourceText.ToString()));

        Assert.Contains(result.GeneratedSources, source => source.HintName == "ElementContextMenuFixCommand000.g.cs");
        Assert.Contains(result.GeneratedSources, source => source.HintName == "ElementContextMenuFixCommand191.g.cs");
        Assert.Contains(result.GeneratedSources, source => source.HintName == "ElementContextMenuIgnoreCommand000.g.cs");
        Assert.Contains(result.GeneratedSources, source => source.HintName == "ElementContextMenuIgnoreCommand191.g.cs");
        Assert.Contains(
            "public sealed class ElementContextMenuFixCommand000 : ElementContextMenuFixCommand",
            generated,
            StringComparison.Ordinal);
        Assert.Contains(
            "public sealed class ElementContextMenuFixCommand191 : ElementContextMenuFixCommand",
            generated,
            StringComparison.Ordinal);
        Assert.Contains(
            "public sealed class ElementContextMenuIgnoreCommand000 : ElementContextMenuIgnoreCommand",
            generated,
            StringComparison.Ordinal);
        Assert.Contains(
            "public sealed class ElementContextMenuIgnoreCommand191 : ElementContextMenuIgnoreCommand",
            generated,
            StringComparison.Ordinal);
    }

    private static GeneratorRunResult RunGenerator()
    {
        CSharpParseOptions parseOptions = new(LanguageVersion.CSharp12);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Compilation compilation = CSharpCompilation.Create(
            "Tests",
            [],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new ElementContextMenuCommandsGenerator().AsSourceGenerator()],
            parseOptions: parseOptions);

        driver = driver.RunGenerators(compilation, cancellationToken);

        return driver.GetRunResult().Results[0];
    }

    private static int CountMatches(string source, string pattern) =>
        Regex.Matches(source, pattern).Count;
}
