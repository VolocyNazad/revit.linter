using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Xunit;

namespace Revit.Linter.Localization.Generator.Tests;

public sealed class LocalizationPropertiesGeneratorTests
{
    [Fact]
    public void Linked_resource_is_resolved_from_localization_assembly()
    {
        CultureInfo previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
            Assert.Equal("Отчеты:", LocalizationResourceReader.GetString(
                "Revit.Linter.Localization.DiagnosticReportPresenter.ViewModels.DiagnosticReportViewModel",
                "reports_text"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void Attribute_generates_property_for_each_resource_key()
    {
        const string source = """
            namespace Sample;
            [Revit.Linter.Localization.GenerateLocalizedProperties]
            internal partial class SampleViewModel
            {
                private Microsoft.Extensions.Localization.IStringLocalizerFactory _localizerFactory = null!;
            }
            """;
        const string resource = """
            <root>
              <data name="reports_text"><value>Reports:</value></data>
              <data name="severity_header"><value>Severity</value></data>
              <data name="count_format"><value>Count: {0}</value></data>
            </root>
            """;

        string generated = RunGenerator(source, "src/Revit.Linter.Localization/Sample/SampleViewModel.resx", resource);

        Assert.Contains("public string ReportsText => Strings.ReportsText;", generated, StringComparison.Ordinal);
        Assert.Contains("public string SeverityHeader => Strings.SeverityHeader;", generated, StringComparison.Ordinal);
        Assert.Contains("\"reports_text\"", generated, StringComparison.Ordinal);
        Assert.Contains("public static class Strings", generated, StringComparison.Ordinal);
        Assert.Contains(
            "public static string FormatCountFormat(object? argument0) => string.Format(",
            generated,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Generated_code_compiles_for_instances_static_generic_and_additional_sources()
    {
        const string source = """
            namespace Sample;
            [Revit.Linter.Localization.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel
            {
            }

            [Revit.Linter.Localization.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations;

            [Revit.Linter.Localization.GenerateLocalizedProperties]
            internal sealed partial class GenericViewModel<T>
                where T : class, new()
            {
            }

            [Revit.Linter.Localization.GenerateLocalizedProperties(typeof(ExtraSource))]
            internal sealed partial class CompositeViewModel
            {
            }

            internal sealed partial class ExtraSource
            {
            }
            """;

        CSharpCompilation compilation = RunGeneratorCompilation(
            source,
            [
                ("src/Revit.Linter.Localization/Sample/SampleViewModel.resx",
                    "<root><data name=\"sample_text\"><value>Sample</value></data><data name=\"count_format\"><value>Count: {0}</value></data></root>"),
                ("src/Revit.Linter.Localization/Sample/SampleLocalizations.resx",
                    "<root><data name=\"static_text\"><value>Static</value></data></root>"),
                ("src/Revit.Linter.Localization/Sample/GenericViewModel.resx",
                    "<root><data name=\"generic_text\"><value>Generic</value></data></root>"),
                ("src/Revit.Linter.Localization/Sample/CompositeViewModel.resx",
                    "<root><data name=\"own_text\"><value>Own</value></data></root>"),
                ("src/Revit.Linter.Localization/Sample/ExtraSource.resx",
                    "<root><data name=\"extra_text\"><value>Extra</value></data></root>"),
            ]);

        Diagnostic[] errors = compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors.Select(error => error.ToString())));
    }

    [Fact]
    public void Additional_resource_type_provides_fallback_keys_and_lookup()
    {
        const string source = """
            namespace Sample;
            [Revit.Linter.Localization.GenerateLocalizedProperties(typeof(ExtraSource))]
            internal sealed partial class SampleViewModel
            {
            }

            internal sealed partial class ExtraSource
            {
            }
            """;
        const string resource = """
            <root>
              <data name="own_text"><value>Own</value></data>
            </root>
            """;
        const string extraResource = """
            <root>
              <data name="extra_text"><value>Extra</value></data>
            </root>
            """;

        string generated = RunGenerator(
            source,
            [
                ("src/Revit.Linter.Localization/Sample/SampleViewModel.resx", resource),
                ("src/Revit.Linter.Localization/Sample/ExtraSource.resx", extraResource),
            ]);

        Assert.Contains("public string ExtraText", generated, StringComparison.Ordinal);
        Assert.Contains("public string OwnText", generated, StringComparison.Ordinal);
        Assert.Contains(
            "TryGetString(\"Revit.Linter.Localization.Sample.SampleViewModel\", key, out value)",
            generated,
            StringComparison.Ordinal);
        Assert.Contains(
            "TryGetString(\"Revit.Linter.Localization.Sample.ExtraSource\", key, out value)",
            generated,
            StringComparison.Ordinal);
        Assert.Contains(
            "GetString(\"Revit.Linter.Localization.Sample.ExtraSource\", \"extra_text\")",
            generated,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Generic_annotated_class_keeps_type_parameters_and_constraints()
    {
        const string source = """
            namespace Sample;
            [Revit.Linter.Localization.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel<T>
                where T : class, IDisposable, new()
            {
            }
            """;
        const string resource = """
            <root>
              <data name="reports_text"><value>Reports:</value></data>
            </root>
            """;

        string generated = RunGenerator(
            source,
            "src/Revit.Linter.Localization/Sample/SampleViewModel.resx",
            resource);

        Assert.Contains("partial class SampleViewModel<T>", generated, StringComparison.Ordinal);
        Assert.Contains("where T :", generated, StringComparison.Ordinal);
        Assert.Contains("class", generated, StringComparison.Ordinal);
        Assert.Contains("IDisposable", generated, StringComparison.Ordinal);
        Assert.Contains("new()", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Static_annotated_class_gets_generated_accessor_members()
    {
        const string source = """
            namespace Sample;
            [Revit.Linter.Localization.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations;
            """;
        const string resource = """
            <root>
              <data name="title_text"><value>Title</value></data>
              <data name="message_format"><value>Message: {0}</value></data>
            </root>
            """;

        string generated = RunGenerator(
            source,
            "src/Revit.Linter.Localization/Sample/SampleLocalizations.resx",
            resource);

        Assert.Contains("static partial class SampleLocalizations", generated, StringComparison.Ordinal);
        Assert.Contains("public const string ResourceBaseName", generated, StringComparison.Ordinal);
        Assert.Contains("public static string GetString(string key)", generated, StringComparison.Ordinal);
        Assert.Contains("public static string TitleText", generated, StringComparison.Ordinal);
        Assert.Contains("public static string FormatMessageFormat(object? argument0)", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Missing_key_event_is_raised_once_for_a_missing_pair()
    {
        const string baseName = "Revit.Linter.Localization.DiagnosticSeverityLocalizations";
        const string key = "missing_event_key_for_test";
        List<LocalizationMissingKeyEventArgs> events = [];
        EventHandler<LocalizationMissingKeyEventArgs> handler = (_, args) => events.Add(args);
        LocalizationResourceReader.MissingKey += handler;
        try
        {
            Assert.False(LocalizationResourceReader.TryGetString(baseName, key, out string value));
            Assert.Equal(key, value);
            Assert.False(LocalizationResourceReader.TryGetString(baseName, key, out _));

            LocalizationMissingKeyEventArgs raised = Assert.Single(events);
            Assert.Equal(baseName, raised.ResourceBaseName);
            Assert.Equal(key, raised.Key);
            Assert.Equal(CultureInfo.CurrentUICulture.Name, raised.Culture.Name);
        }
        finally
        {
            LocalizationResourceReader.MissingKey -= handler;
        }
    }

    [Fact]
    public void Analyzer_reports_unknown_constant_key()
    {
        const string source = """
            namespace Sample;
            internal static class Caller
            {
                public static string Text =>
                    Revit.Linter.Localization.LocalizationResourceReader.GetString(
                        "Revit.Linter.Localization.Sample.SampleViewModel",
                        "missing_text");
            }
            """;
        Diagnostic diagnostic = Assert.Single(RunAnalyzer(source, "SampleViewModel.resx", "<root><data name=\"known_text\"><value>Known</value></data></root>"));
        Assert.Equal("LOC001", diagnostic.Id);
        Assert.Contains("missing_text", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Analyzer_reports_unknown_resource_base_name()
    {
        const string source = """
            namespace Sample;
            internal static class Caller
            {
                public static string Text =>
                    Revit.Linter.Localization.LocalizationResourceReader.GetString(
                        "Revit.Linter.Localization.Sample.Missing",
                        "known_text");
            }
            """;
        Diagnostic diagnostic = Assert.Single(RunAnalyzer(source, "SampleViewModel.resx", "<root><data name=\"known_text\"><value>Known</value></data></root>"));
        Assert.Equal("LOC002", diagnostic.Id);
        Assert.Contains("Revit.Linter.Localization.Sample.Missing", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Analyzer_accepts_known_key_through_generated_static_accessor()
    {
        const string source = """
            namespace Sample;
            internal static partial class SampleLocalizations;
            internal static class Caller
            {
                public static string Text => SampleLocalizations.GetString("known_text");
            }
            """;
        Diagnostic[] diagnostics = RunAnalyzer(
            source,
            "SampleLocalizations.resx",
            "<root><data name=\"known_text\"><value>Known</value></data></root>").ToArray();
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Analyzer_accepts_key_from_additional_resource_type()
    {
        const string source = """
            namespace Sample;
            [Revit.Linter.Localization.GenerateLocalizedProperties(typeof(ExtraSource))]
            internal sealed partial class SampleViewModel
            {
                public static class Strings
                {
                    public static string GetString(string key) => key;
                }
            }

            internal sealed partial class ExtraSource
            {
            }

            internal static class Caller
            {
                public static string Text => SampleViewModel.Strings.GetString("extra_text");
            }
            """;
        Diagnostic[] diagnostics = RunAnalyzer(
            source,
            [
                ("src/Revit.Linter.Localization/Sample/SampleViewModel.resx",
                    "<root><data name=\"own_text\"><value>Own</value></data></root>"),
                ("src/Revit.Linter.Localization/Sample/ExtraSource.resx",
                    "<root><data name=\"extra_text\"><value>Extra</value></data></root>"),
            ]).ToArray();
        Assert.Empty(diagnostics);
    }

    private static string RunGenerator(string source, string resourcePath, string resource) =>
        RunGenerator(source, [(resourcePath, resource)]);

    private static string RunGenerator(
        string source,
        (string Path, string Content)[] resources)
    {
        CSharpParseOptions parseOptions = new(LanguageVersion.CSharp12);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(
            source,
            parseOptions,
            cancellationToken: cancellationToken);
        CSharpCompilation compilation = CreateCompilation(syntaxTree, []);
        AdditionalText[] additionalTexts = resources
            .Select(item => (AdditionalText)new InMemoryAdditionalText(item.Path, item.Content))
            .ToArray();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new LocalizationPropertiesGenerator().AsSourceGenerator()],
            additionalTexts,
            parseOptions);

        driver = driver.RunGenerators(compilation, cancellationToken);
        GeneratorRunResult runResult = driver.GetRunResult().Results[0];
        if (runResult.Exception is not null)
            throw new InvalidOperationException(runResult.Exception.ToString());

        return string.Join(
            Environment.NewLine,
            driver.GetRunResult().GeneratedTrees.Select(tree => tree.ToString()));
    }

    private static IEnumerable<Diagnostic> RunAnalyzer(string source, string resourceFileName, string resource) =>
        RunAnalyzer(
            source,
            [($"src/Revit.Linter.Localization/Sample/{resourceFileName}", resource)]);

    private static IEnumerable<Diagnostic> RunAnalyzer(
        string source,
        (string Path, string Content)[] resources)
    {
        CSharpParseOptions parseOptions = new(LanguageVersion.CSharp12);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(
            source,
            parseOptions,
            cancellationToken: cancellationToken);
        CSharpCompilation compilation = CreateCompilation(syntaxTree, []);
        AdditionalText[] additionalTexts = resources
            .Select(item => (AdditionalText)new InMemoryAdditionalText(item.Path, item.Content))
            .ToArray();
        return compilation
            .WithAnalyzers([new LocalizationKeyAnalyzer()], new AnalyzerOptions(additionalTexts.ToImmutableArray()))
            .GetAnalyzerDiagnosticsAsync(cancellationToken)
            .GetAwaiter()
            .GetResult();
    }

    private static CSharpCompilation RunGeneratorCompilation(
        string source,
        (string Path, string Content)[] resources)
    {
        CSharpParseOptions parseOptions = new(LanguageVersion.CSharp12);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(
            source,
            parseOptions,
            cancellationToken: cancellationToken);
        CSharpCompilation compilation = CreateCompilation(syntaxTree, []);
        AdditionalText[] additionalTexts = resources
            .Select(item => (AdditionalText)new InMemoryAdditionalText(item.Path, item.Content))
            .ToArray();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new LocalizationPropertiesGenerator().AsSourceGenerator()],
            additionalTexts,
            parseOptions);
        driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out Compilation outputCompilation,
            out ImmutableArray<Diagnostic> generatorDiagnostics,
            cancellationToken);

        Diagnostic[] generatorErrors = generatorDiagnostics
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.True(
            generatorErrors.Length == 0,
            string.Join(Environment.NewLine, generatorErrors.Select(error => error.ToString())));
        return (CSharpCompilation)outputCompilation;
    }

    private static CSharpCompilation CreateCompilation(SyntaxTree syntaxTree, IEnumerable<MetadataReference> extraReferences)
    {
        string runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)
            ?? throw new InvalidOperationException("The runtime directory is unavailable.");
        List<MetadataReference> references =
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(runtimeDirectory, "System.Runtime.dll")),
            MetadataReference.CreateFromFile(typeof(LocalizationResourceReader).Assembly.Location),
        ];
        references.AddRange(extraReferences);
        return CSharpCompilation.Create(
            "Tests",
            [syntaxTree],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private sealed class InMemoryAdditionalText(string path, string content) : AdditionalText
    {
        public override string Path { get; } = path;
        public override SourceText GetText(CancellationToken cancellationToken = default) =>
            SourceText.From(content, Encoding.UTF8);
    }
}
