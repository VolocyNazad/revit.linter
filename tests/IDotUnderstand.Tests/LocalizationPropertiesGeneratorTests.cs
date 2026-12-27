using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Resources;
using System.Text;
using IDotUnderstand;
using IDotUnderstand.Generator;
using Xunit;

namespace IDotUnderstand.Tests;

public sealed class LocalizationPropertiesGeneratorTests
{
    [Fact]
    public void Linked_resource_is_resolved_from_resource_assembly()
    {
        CultureInfo previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            LocalizationResourceReader.UseResourcesFrom(typeof(LocalizationPropertiesGeneratorTests).Assembly);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
            Assert.Equal("Привет", LocalizationResourceReader.GetString(
                "IDotUnderstand.Tests.TestResources.TestLocalizations",
                "greeting_text"));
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
            [IDotUnderstand.GenerateLocalizedProperties]
            internal partial class SampleViewModel
            {
                private Microsoft.Extensions.Localization.IStringLocalizerFactory _localizerFactory = null!;
            }
            """;
        const string resource = """
            <root>
              <data name="greeting_text"><value>Reports:</value></data>
              <data name="severity_header"><value>Severity</value></data>
              <data name="count_format"><value>Count: {0}</value></data>
            </root>
            """;

        string generated = RunGenerator(source, "src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource);

        Assert.Contains("public string GreetingText => Strings.GreetingText;", generated, StringComparison.Ordinal);
        Assert.Contains("public string SeverityHeader => Strings.SeverityHeader;", generated, StringComparison.Ordinal);
        Assert.Contains("\"greeting_text\"", generated, StringComparison.Ordinal);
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
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel
            {
            }

            [IDotUnderstand.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations;

            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class GenericViewModel<T>
                where T : class, new()
            {
            }

            [IDotUnderstand.GenerateLocalizedProperties(typeof(ExtraSource))]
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
                ("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx",
                    "<root><data name=\"sample_text\"><value>Sample</value></data><data name=\"count_format\"><value>Count: {0}</value></data></root>"),
                ("src/Contoso.Localization.Resources/Sample/SampleLocalizations.resx",
                    "<root><data name=\"static_text\"><value>Static</value></data></root>"),
                ("src/Contoso.Localization.Resources/Sample/GenericViewModel.resx",
                    "<root><data name=\"generic_text\"><value>Generic</value></data></root>"),
                ("src/Contoso.Localization.Resources/Sample/CompositeViewModel.resx",
                    "<root><data name=\"own_text\"><value>Own</value></data></root>"),
                ("src/Contoso.Localization.Resources/Sample/ExtraSource.resx",
                    "<root><data name=\"extra_text\"><value>Extra</value></data></root>"),
            ]);

        Diagnostic[] errors = compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors.Select(error => error.ToString())));
    }

    [Fact]
    public void It_skips_existing_members_observable_properties_and_relay_commands()
    {
        const string source = """
            namespace CommunityToolkit.Mvvm.ComponentModel
            {
                [System.AttributeUsage(System.AttributeTargets.Field)]
                public sealed class ObservablePropertyAttribute : System.Attribute;
            }

            namespace CommunityToolkit.Mvvm.Input
            {
                [System.AttributeUsage(System.AttributeTargets.Method)]
                public sealed class RelayCommandAttribute : System.Attribute;
            }

            namespace Sample;

            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel
            {
                public string Header { get; } = "manual";

                [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
                private bool _isBusy;

                [CommunityToolkit.Mvvm.Input.RelayCommand]
                private void Save()
                {
                }
            }
            """;
        const string resource = """
            <root>
              <data name="header"><value>Header</value></data>
              <data name="isBusy"><value>Busy</value></data>
              <data name="isBusyText"><value>Busy text</value></data>
              <data name="saveCommand"><value>Save</value></data>
              <data name="title"><value>Title</value></data>
            </root>
            """;

        string generated = RunGenerator(source, "src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource);

        Assert.DoesNotContain("public string Header =>", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("public string IsBusy =>", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("public string SaveCommand =>", generated, StringComparison.Ordinal);
        Assert.Contains("public string IsBusyText =>", generated, StringComparison.Ordinal);
        Assert.Contains("public string Title =>", generated, StringComparison.Ordinal);
        Assert.Contains("public static string IsBusy =>", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_reports_skipped_property_collision()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel
            {
                public string Header { get; } = "manual";
            }
            """;
        const string resource = """
            <root>
              <data name="header"><value>Header</value></data>
            </root>
            """;

        Diagnostic diagnostic = Assert.Single(RunGeneratorDiagnostics(
            source,
            [("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource)]));

        Assert.Equal("LOC006", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains("Header", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_reports_skipped_static_property_collision()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations
            {
                public const string ResourceBaseName = "manual";
            }
            """;
        const string resource = """
            <root>
              <data name="resourceBaseName"><value>Base</value></data>
              <data name="title"><value>Title</value></data>
            </root>
            """;

        Diagnostic diagnostic = Assert.Single(RunGeneratorDiagnostics(
            source,
            [("src/Contoso.Localization.Resources/Sample/SampleLocalizations.resx", resource)]));

        Assert.Equal("LOC006", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains("ResourceBaseName", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void It_hides_inherited_members_with_new_modifier()
    {
        const string source = """
            namespace Sample;

            internal abstract class BaseViewModel
            {
                public string Header { get; } = "base";
            }

            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel : BaseViewModel
            {
            }
            """;
        const string resource = """
            <root>
              <data name="header"><value>Header</value></data>
            </root>
            """;

        string generated = RunGenerator(source, "src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource);

        Assert.Contains("public new string Header =>", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void It_skips_keys_that_shadow_type_names_used_in_the_class()
    {
        const string source = """
            namespace Sample;

            internal sealed class Status;

            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel
            {
                private Status? _status;

                public Status? GetStatus() => _status;
            }
            """;
        const string resource = """
            <root>
              <data name="status"><value>Status</value></data>
              <data name="title"><value>Title</value></data>
            </root>
            """;

        string generated = RunGenerator(source, "src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource);

        Assert.DoesNotContain("public string Status =>", generated, StringComparison.Ordinal);
        Assert.Contains("public string Title =>", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void It_hides_generated_base_members_without_warnings()
    {
        const string source = """
            namespace Sample;

            [IDotUnderstand.GenerateLocalizedProperties]
            internal class BaseViewModel
            {
            }

            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed class SampleViewModel : BaseViewModel
            {
            }
            """;
        const string baseResource = """
            <root>
              <data name="header"><value>Header</value></data>
            </root>
            """;
        const string derivedResource = """
            <root>
              <data name="header"><value>Header</value></data>
              <data name="title"><value>Title</value></data>
            </root>
            """;

        (string Path, string Content)[] resources =
        [
            ("src/Contoso.Localization.Resources/Sample/BaseViewModel.resx", baseResource),
            ("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", derivedResource),
        ];
        string generated = RunGenerator(source, resources);
        CSharpCompilation compilation = RunGeneratorCompilation(source, resources);
        Diagnostic[] diagnostics = compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error
                || diagnostic.Id is "CS0108" or "CS0109")
            .ToArray();

        Assert.Contains("public new string Header =>", generated, StringComparison.Ordinal);
        Assert.Contains("public new static class Strings", generated, StringComparison.Ordinal);
        Assert.True(
            diagnostics.Length == 0,
            string.Join(Environment.NewLine, diagnostics.Select(diagnostic => diagnostic.ToString())));
    }

    [Fact]
    public void Additional_resource_type_provides_fallback_keys_and_lookup()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties(typeof(ExtraSource))]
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
                ("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource),
                ("src/Contoso.Localization.Resources/Sample/ExtraSource.resx", extraResource),
            ]);

        Assert.Contains("public string ExtraText", generated, StringComparison.Ordinal);
        Assert.Contains("public string OwnText", generated, StringComparison.Ordinal);
        Assert.Contains(
            "TryGetString(\"Contoso.Localization.Sample.SampleViewModel\", key, out value)",
            generated,
            StringComparison.Ordinal);
        Assert.Contains(
            "TryGetString(\"Contoso.Localization.Sample.ExtraSource\", key, out value)",
            generated,
            StringComparison.Ordinal);
        Assert.Contains(
            "GetString(\"Contoso.Localization.Sample.ExtraSource\", \"extra_text\")",
            generated,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Generic_annotated_class_keeps_type_parameters_and_constraints()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel<T>
                where T : class, IDisposable, new()
            {
            }
            """;
        const string resource = """
            <root>
              <data name="greeting_text"><value>Reports:</value></data>
            </root>
            """;

        string generated = RunGenerator(
            source,
            "src/Contoso.Localization.Resources/Sample/SampleViewModel.resx",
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
            [IDotUnderstand.GenerateLocalizedProperties]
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
            "src/Contoso.Localization.Resources/Sample/SampleLocalizations.resx",
            resource);

        Assert.Contains("static partial class SampleLocalizations", generated, StringComparison.Ordinal);
        Assert.Contains("public const string ResourceBaseName", generated, StringComparison.Ordinal);
        Assert.Contains("public static string GetString(string key)", generated, StringComparison.Ordinal);
        Assert.Contains("public static string TitleText", generated, StringComparison.Ordinal);
        Assert.Contains("public static string FormatMessageFormat(object? argument0)", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Resource_assembly_can_be_selected_at_runtime()
    {
        Assembly original = LocalizationResourceReader.ResourceAssembly;
        CultureInfo previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            LocalizationResourceReader.UseResourcesFrom(typeof(LocalizationPropertiesGeneratorTests).Assembly);

            Assert.Same(typeof(LocalizationPropertiesGeneratorTests).Assembly, LocalizationResourceReader.ResourceAssembly);
            Assert.Equal(
                "Hello",
                LocalizationResourceReader.GetString(
                    "IDotUnderstand.Tests.TestResources.TestLocalizations",
                    "greeting_text"));
        }
        finally
        {
            LocalizationResourceReader.UseResourcesFrom(original);
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void Custom_build_properties_drive_generated_names_and_analyzer_lookup()
    {
        const string source = """
            namespace Contoso.Runtime
            {
                [System.AttributeUsage(System.AttributeTargets.Class)]
                public sealed class GenerateLocalizedPropertiesAttribute : System.Attribute
                {
                }

                public static class LocalizationResourceReader
                {
                    public static string GetString(string baseName, string key) => key;
                }
            }

            namespace Sample
            {
                [Contoso.Runtime.GenerateLocalizedProperties]
                internal sealed partial class SampleViewModel
                {
                }

                internal static class Caller
                {
                    public static string Text =>
                        Contoso.Runtime.LocalizationResourceReader.GetString(
                            "Contoso.Localization.Sample.SampleViewModel",
                            "known_text");
                }
            }
            """;
        const string resource = """
            <root>
              <data name="known_text"><value>Known</value></data>
            </root>
            """;
        Dictionary<string, string> properties = new()
        {
            ["build_property.LocalizationRootNamespace"] = "Contoso",
            ["build_property.LocalizationNamespace"] = "Contoso.Localization",
            ["build_property.LocalizationRuntimeNamespace"] = "Contoso.Runtime",
            ["build_property.LocalizationAssemblyName"] = "Contoso.Localization",
            ["build_property.LocalizationSourceFolder"] = "lib",
        };

        string generated = RunGenerator(
            source,
            [("lib/Contoso.Localization/Sample/SampleViewModel.resx", resource)],
            properties);

        Assert.Contains("Contoso.Localization.Sample.SampleViewModel", generated, StringComparison.Ordinal);
        Assert.Contains("global::Contoso.Runtime.LocalizationResourceReader", generated, StringComparison.Ordinal);
        Assert.Empty(RunAnalyzer(
            source,
            [("lib/Contoso.Localization/Sample/SampleViewModel.resx", resource)],
            properties));
    }

    [Fact]
    public void Missing_key_event_is_raised_once_for_a_missing_pair()
    {
        const string baseName = "IDotUnderstand.Tests.TestResources.TestLocalizations";
        const string key = "missing_event_key_for_test";
        List<LocalizationMissingKeyEventArgs> events = [];
        EventHandler<LocalizationMissingKeyEventArgs> handler = (_, args) => events.Add(args);
        LocalizationResourceReader.UseResourcesFrom(typeof(LocalizationPropertiesGeneratorTests).Assembly);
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
                    IDotUnderstand.LocalizationResourceReader.GetString(
                        "Contoso.Localization.Sample.SampleViewModel",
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
                    IDotUnderstand.LocalizationResourceReader.GetString(
                        "Contoso.Localization.Sample.Missing",
                        "known_text");
            }
            """;
        Diagnostic diagnostic = Assert.Single(RunAnalyzer(source, "SampleViewModel.resx", "<root><data name=\"known_text\"><value>Known</value></data></root>"));
        Assert.Equal("LOC002", diagnostic.Id);
        Assert.Contains("Contoso.Localization.Sample.Missing", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Analyzer_accepts_known_key_through_generated_static_accessor()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations
            {
                public static string GetString(string key) => key;
            }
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
    public void Analyzer_reports_unknown_key_through_generated_static_accessor()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations
            {
                public static string GetString(string key) => key;
            }
            internal static class Caller
            {
                public static string Text => SampleLocalizations.GetString("missing_text");
            }
            """;
        Diagnostic diagnostic = Assert.Single(RunAnalyzer(
            source,
            "SampleLocalizations.resx",
            "<root><data name=\"known_text\"><value>Known</value></data></root>"));
        Assert.Equal("LOC001", diagnostic.Id);
    }

    [Fact]
    public void Analyzer_accepts_key_from_additional_resource_type()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties(typeof(ExtraSource))]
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
                ("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx",
                    "<root><data name=\"own_text\"><value>Own</value></data></root>"),
                ("src/Contoso.Localization.Resources/Sample/ExtraSource.resx",
                    "<root><data name=\"extra_text\"><value>Extra</value></data></root>"),
            ]).ToArray();
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Generator_reports_invalid_resource_key()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel;
            """;
        const string resource = """
            <root>
              <data name="1st"><value>First</value></data>
            </root>
            """;

        Diagnostic diagnostic = Assert.Single(RunGeneratorDiagnostics(
            source,
            [("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource)]));

        Assert.Equal("LOC003", diagnostic.Id);
        Assert.Contains("1st", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_reports_duplicate_property_name()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel;
            """;
        const string resource = """
            <root>
              <data name="foo_bar"><value>First</value></data>
              <data name="foo-bar"><value>Second</value></data>
            </root>
            """;

        Diagnostic diagnostic = Assert.Single(RunGeneratorDiagnostics(
            source,
            [("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource)]));

        Assert.Equal("LOC004", diagnostic.Id);
        Assert.Contains("FooBar", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_reports_unsupported_annotated_record()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial record SampleViewModel
            {
            }
            """;
        const string resource = """
            <root>
              <data name="known_text"><value>Known</value></data>
            </root>
            """;

        Diagnostic diagnostic = Assert.Single(RunGeneratorDiagnostics(
            source,
            [("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource)]));

        Assert.Equal("LOC005", diagnostic.Id);
    }

    [Fact]
    public void Generator_treats_triple_braces_as_escaped_braces_around_a_placeholder()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations;
            """;
        const string resource = """
            <root>
              <data name="braces_format"><value>{{{0}}}</value></data>
            </root>
            """;

        string generated = RunGenerator(
            source,
            "src/Contoso.Localization.Resources/Sample/SampleLocalizations.resx",
            resource);

        Assert.Contains(
            "public static string FormatBracesFormat(object? argument0) => string.Format(",
            generated,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Generator_supports_types_in_the_global_namespace()
    {
        const string source = """
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel;
            """;
        const string resource = """
            <root>
              <data name="known_text"><value>Known</value></data>
            </root>
            """;

        string generated = RunGenerator(
            source,
            "src/Contoso.Localization.Resources/SampleViewModel.resx",
            resource);

        Assert.DoesNotContain("namespace ", generated, StringComparison.Ordinal);
        Assert.Contains("partial class SampleViewModel", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Analyzer_handles_reordered_named_arguments()
    {
        const string source = """
            namespace Sample;
            internal static class Caller
            {
                public static string Text =>
                    IDotUnderstand.LocalizationResourceReader.GetString(
                        key: "missing_text",
                        baseName: "Contoso.Localization.Sample.SampleViewModel");
            }
            """;

        Diagnostic diagnostic = Assert.Single(RunAnalyzer(
            source,
            "SampleViewModel.resx",
            "<root><data name=\"known_text\"><value>Known</value></data></root>"));

        Assert.Equal("LOC001", diagnostic.Id);
        Assert.Contains("missing_text", diagnostic.GetMessage(CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public void Analyzer_merges_keys_from_duplicate_resource_base_names()
    {
        const string source = """
            namespace Sample;
            internal static class Caller
            {
                public static string Text =>
                    IDotUnderstand.LocalizationResourceReader.GetString(
                        "Contoso.Localization.Sample.Sample",
                        "first_file_text");
            }
            """;
        Diagnostic[] diagnostics = RunAnalyzer(
            source,
            [
                ("src/Contoso.Localization.Resources/Sample/Sample.resx",
                    "<root><data name=\"first_file_text\"><value>First</value></data></root>"),
                ("src/Contoso/Resources/Sample.resx",
                    "<root><data name=\"second_file_text\"><value>Second</value></data></root>"),
            ]).ToArray();

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Generator_reuses_unchanged_type_output_when_another_type_is_added()
    {
        const string firstSource = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class FirstViewModel;
            """;
        const string secondSource = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SecondViewModel;
            """;
        (string Path, string Content)[] resources =
        [
            ("src/Contoso.Localization.Resources/Sample/FirstViewModel.resx",
                "<root><data name=\"first_text\"><value>First</value></data></root>"),
            ("src/Contoso.Localization.Resources/Sample/SecondViewModel.resx",
                "<root><data name=\"second_text\"><value>Second</value></data></root>"),
        ];
        CSharpParseOptions parseOptions = new(LanguageVersion.CSharp12);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        SyntaxTree firstTree = CSharpSyntaxTree.ParseText(
            firstSource,
            parseOptions,
            cancellationToken: cancellationToken);
        CSharpCompilation firstCompilation = CreateCompilation(firstTree, []);
        AdditionalText[] additionalTexts = resources
            .Select(item => (AdditionalText)new InMemoryAdditionalText(item.Path, item.Content))
            .ToArray();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new LocalizationPropertiesGenerator().AsSourceGenerator()],
            additionalTexts,
            parseOptions,
            CreateOptionsProvider(null),
            new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(firstCompilation, cancellationToken);
        SyntaxTree secondTree = CSharpSyntaxTree.ParseText(
            secondSource,
            parseOptions,
            cancellationToken: cancellationToken);
        driver = driver.RunGenerators(firstCompilation.AddSyntaxTrees(secondTree), cancellationToken);

        GeneratorRunResult result = driver.GetRunResult().Results[0];
        Assert.Equal(2, driver.GetRunResult().GeneratedTrees.Length);
        string[] outputReasons = result.TrackedOutputSteps
            .SelectMany(step => step.Value)
            .SelectMany(step => step.Outputs)
            .Select(output => output.Reason.ToString())
            .ToArray();
        Assert.True(
            outputReasons.Any(reason => reason is "Cached" or "Unchanged"),
            string.Join(", ", outputReasons));
    }

    [Fact]
    public void Generator_reports_punctuation_only_key_as_invalid()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal sealed partial class SampleViewModel;
            """;
        const string resource = """
            <root>
              <data name="---"><value>Separator</value></data>
            </root>
            """;

        Diagnostic diagnostic = Assert.Single(RunGeneratorDiagnostics(
            source,
            [("src/Contoso.Localization.Resources/Sample/SampleViewModel.resx", resource)]));

        Assert.Equal("LOC003", diagnostic.Id);
    }

    [Fact]
    public void Generator_reports_nested_annotated_class_as_unsupported()
    {
        const string source = """
            namespace Sample;
            internal partial class Outer
            {
                [IDotUnderstand.GenerateLocalizedProperties]
                internal sealed partial class SampleViewModel;
            }
            """;

        Diagnostic diagnostic = Assert.Single(RunGeneratorDiagnostics(source, []));

        Assert.Equal("LOC005", diagnostic.Id);
    }

    [Fact]
    public void Generator_generates_format_method_for_more_than_three_arguments()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations;
            """;
        const string resource = """
            <root>
              <data name="many_format"><value>{0} {1} {2} {3}</value></data>
            </root>
            """;

        string generated = RunGenerator(
            source,
            "src/Contoso.Localization.Resources/Sample/SampleLocalizations.resx",
            resource);

        Assert.Contains(
            "public static string FormatManyFormat(object? argument0, object? argument1, object? argument2, object? argument3) => string.Format(",
            generated,
            StringComparison.Ordinal);
        Assert.Contains("argument3);", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void Malformed_resource_is_skipped_without_failing_generator_or_analyzer()
    {
        const string source = """
            namespace Sample;
            [IDotUnderstand.GenerateLocalizedProperties]
            internal static partial class SampleLocalizations;
            """;

        string generated = RunGenerator(
            source,
            "src/Contoso.Localization.Resources/Sample/SampleLocalizations.resx",
            "<root><data name=\"broken\"");
        Assert.DoesNotContain("partial class SampleLocalizations", generated, StringComparison.Ordinal);
        Assert.Empty(RunAnalyzer(
            source,
            "SampleLocalizations.resx",
            "<root><data name=\"broken\""));
    }

    [Fact]
    public void Runtime_resolves_resources_from_loaded_assemblies_without_explicit_selection()
    {
        const string baseName = "RuntimeLoadedAssemblyTest.Set";
        const string key = "greeting";
        CultureInfo previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            _ = CreateResourceAssembly($"{baseName}.resources", key, "Value");

            Assert.True(LocalizationResourceReader.TryGetString(baseName, key, out string value));
            Assert.Equal("Value", value);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void Runtime_ignores_dynamic_assemblies_when_checking_for_resources()
    {
        const string baseName = "RuntimeDynamicAssemblyTest.Missing.Set";
        AssemblyBuilder dynamicAssembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("RuntimeDynamicAssemblyTest"),
            AssemblyBuilderAccess.Run);
        _ = dynamicAssembly.DefineDynamicModule("Main");
        MethodInfo hasResource = typeof(LocalizationResourceReader).GetMethod(
            "HasResource",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("HasResource method was not found.");

        object? result = hasResource.Invoke(null, [dynamicAssembly, baseName]);

        Assert.False(result is true);
    }

    [Fact]
    public void Runtime_caches_unresolved_base_names_until_use_resources_from_clears_cache()
    {
        const string baseName = "RuntimeCacheTest.Dynamic.Set";
        const string key = "greeting";
        CultureInfo previousCulture = CultureInfo.CurrentUICulture;
        Assembly original = LocalizationResourceReader.ResourceAssembly;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            LocalizationResourceReader.UseResourcesFrom(typeof(LocalizationPropertiesGeneratorTests).Assembly);
            Assert.False(LocalizationResourceReader.TryGetString(baseName, key, out _));

            Assembly dynamicAssembly = CreateResourceAssembly($"{baseName}.resources", key, "Value");
            Assert.NotNull(dynamicAssembly);
            Assert.False(LocalizationResourceReader.TryGetString(baseName, key, out _));

            LocalizationResourceReader.UseResourcesFrom(original);
            Assert.True(LocalizationResourceReader.TryGetString(baseName, key, out string value));
            Assert.Equal("Value", value);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
            LocalizationResourceReader.UseResourcesFrom(original);
        }
    }

    private static Assembly CreateResourceAssembly(string resourceName, string key, string value)
    {
        byte[] resourceBytes;
        using (MemoryStream resourceStream = new())
        {
            using (ResourceWriter writer = new(resourceStream))
            {
                writer.AddResource(key, value);
                writer.Generate();
            }
            resourceBytes = resourceStream.ToArray();
        }

        CSharpCompilation compilation = CSharpCompilation.Create(
            "DynamicLocalizationResources",
            [],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using MemoryStream assemblyStream = new();
        EmitResult result = compilation.Emit(
            assemblyStream,
            manifestResources:
            [
                new ResourceDescription(
                    resourceName,
                    () => new MemoryStream(resourceBytes),
                    isPublic: true),
            ]);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return Assembly.Load(assemblyStream.ToArray());
    }

    private static ImmutableArray<Diagnostic> RunGeneratorDiagnostics(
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
            parseOptions,
            CreateOptionsProvider(null));

        driver = driver.RunGenerators(compilation, cancellationToken);
        GeneratorRunResult runResult = driver.GetRunResult().Results[0];
        if (runResult.Exception is not null)
            throw new InvalidOperationException(runResult.Exception.ToString());

        return runResult.Diagnostics;
    }

    private static string RunGenerator(string source, string resourcePath, string resource) =>
        RunGenerator(source, [(resourcePath, resource)]);

    private static string RunGenerator(
        string source,
        (string Path, string Content)[] resources,
        IReadOnlyDictionary<string, string>? properties = null)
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
            parseOptions,
            CreateOptionsProvider(properties));

        driver = driver.RunGenerators(compilation, cancellationToken);
        GeneratorRunResult runResult = driver.GetRunResult().Results[0];
        if (runResult.Exception is not null)
            throw new InvalidOperationException(runResult.Exception.ToString());

        return string.Join(
            Environment.NewLine,
            driver.GetRunResult().GeneratedTrees.Select(tree => tree.ToString()));
    }

    private static ImmutableArray<Diagnostic> RunAnalyzer(string source, string resourceFileName, string resource) =>
        RunAnalyzer(
            source,
            [($"src/Contoso.Localization.Resources/Sample/{resourceFileName}", resource)]);

    private static ImmutableArray<Diagnostic> RunAnalyzer(
        string source,
        (string Path, string Content)[] resources,
        IReadOnlyDictionary<string, string>? properties = null)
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
            .WithAnalyzers(
                [new LocalizationKeyAnalyzer()],
                new AnalyzerOptions(
                    additionalTexts.ToImmutableArray(),
                    CreateOptionsProvider(properties)))
            .GetAnalyzerDiagnosticsAsync(cancellationToken)
            .GetAwaiter()
            .GetResult();
    }

    private static InMemoryOptionsProvider CreateOptionsProvider(
        IReadOnlyDictionary<string, string>? properties)
    {
        Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase)
        {
            ["build_property.LocalizationRootNamespace"] = "Contoso",
            ["build_property.LocalizationNamespace"] = "Contoso.Localization",
            ["build_property.LocalizationRuntimeNamespace"] = "IDotUnderstand",
            ["build_property.LocalizationAssemblyName"] = "Contoso.Localization.Resources",
            ["build_property.LocalizationSourceFolder"] = "src",
        };
        if (properties is not null)
        {
            foreach (KeyValuePair<string, string> property in properties)
                values[property.Key] = property.Value;
        }

        return new InMemoryOptionsProvider(values);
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
            MetadataReference.CreateFromFile(Path.Combine(runtimeDirectory, "netstandard.dll")),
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

    private sealed class InMemoryOptionsProvider(IReadOnlyDictionary<string, string> values)
        : AnalyzerConfigOptionsProvider
    {
        private readonly InMemoryOptions _options = new(values);

        public override AnalyzerConfigOptions GlobalOptions => _options;
        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => _options;
        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => _options;
    }

    private sealed class InMemoryOptions(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override bool TryGetValue(string key, out string value)
        {
            if (values.TryGetValue(key, out string? found))
            {
                value = found;
                return true;
            }

            value = string.Empty;
            return false;
        }
    }
}
