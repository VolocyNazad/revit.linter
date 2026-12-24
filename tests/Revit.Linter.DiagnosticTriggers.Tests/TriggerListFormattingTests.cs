using System.Globalization;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggersPresenter.ViewModels;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerListFormattingTests
{
    [Theory]
    [InlineData("documentSaved", "after save", "после сохранения")]
    [InlineData("documentSynchronized", "after synchronize", "после синхронизации")]
    [InlineData("documentClosing", "before close", "перед закрытием")]
    [InlineData("documentOpened", "after open", "после открытия")]
    public void Event_sources_are_formatted_in_both_languages(
        string sourceType, string english, string russian)
    {
        TriggerCondition condition = Any(Source(sourceType));

        Assert.Equal(english, WithCulture("en", () => CreateItem(condition).WhenText));
        Assert.Equal(russian, WithCulture("ru", () => CreateItem(condition).WhenText));
    }

    [Fact]
    public void Unknown_source_is_shown_as_written()
    {
        TriggerCondition condition = Any(Source("customSource"));

        Assert.Equal("customSource", CreateItem(condition).WhenText);
    }

    [Fact]
    public void Nested_groups_flatten_same_operator_and_keep_parentheses_for_mixed_groups()
    {
        TriggerCondition flattened = Any(
            Source("documentSaved"),
            Any(Source("documentSynchronized"), Source("time", timeOfDay: "18:00")));
        TriggerCondition mixed = Any(
            Source("documentSaved"),
            All(Source("documentSynchronized"), Source("time", timeOfDay: "18:00")));
        TriggerCondition singleChild = Any(Source("documentSaved"));

        Assert.Equal(
            "after save or after synchronize or at 18:00",
            WithCulture("en", () => CreateItem(flattened).WhenText));
        Assert.Equal(
            "after save or (after synchronize and at 18:00)",
            WithCulture("en", () => CreateItem(mixed).WhenText));
        Assert.Equal("after save", WithCulture("en", () => CreateItem(singleChild).WhenText));
    }

    [Fact]
    public void Nested_group_with_one_child_does_not_add_parentheses()
    {
        TriggerCondition condition = All(
            Source("documentSaved"),
            Any(Source("documentSynchronized")));

        Assert.Equal(
            "after save and after synchronize",
            WithCulture("en", () => CreateItem(condition).WhenText));
    }

    [Fact]
    public void Time_source_with_weekdays_and_window_is_formatted_in_words()
    {
        TriggerCondition condition = Any(Source(
            "time",
            timeOfDay: "18:00",
            days: ["Mon", "Tue", "Wed", "Thu", "Fri"]));
        TriggerWindowSettings window = new()
        {
            Intervals = [new TriggerWindowInterval { From = "18:00", To = "24:00" }],
        };

        Assert.Equal(
            "at 18:00 on weekdays · only from 18:00 to 24:00",
            WithCulture("en", () => CreateItem(condition, window).WhenText));
        Assert.Equal(
            "в 18:00 по будням · только с 18:00 до 24:00",
            WithCulture("ru", () => CreateItem(condition, window).WhenText));
    }

    [Fact]
    public void Time_source_days_are_grouped_and_sorted()
    {
        TriggerCondition weekends = Any(Source("time", timeOfDay: "18:00", days: ["Sun", "Sat"]));
        TriggerCondition customDays = Any(Source("time", timeOfDay: "18:00", days: ["Fri", "Mon"]));
        TriggerCondition allDays = Any(Source(
            "time",
            timeOfDay: "18:00",
            days: ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]));
        TriggerCondition invalidDay = Any(Source("time", timeOfDay: "18:00", days: ["Funday"]));

        Assert.Equal("at 18:00 on weekends", WithCulture("en", () => CreateItem(weekends).WhenText));
        Assert.Equal("в 18:00 по выходным", WithCulture("ru", () => CreateItem(weekends).WhenText));
        Assert.Equal("at 18:00 on Mon, Fri", WithCulture("en", () => CreateItem(customDays).WhenText));
        Assert.Equal("at 18:00", WithCulture("en", () => CreateItem(allDays).WhenText));
        Assert.Equal("at 18:00 on Funday", WithCulture("en", () => CreateItem(invalidDay).WhenText));
    }

    [Theory]
    [InlineData("45s", "every 45 s", "раз в 45 с")]
    [InlineData("90m", "every 90 min", "раз в 90 мин")]
    [InlineData("2h", "every 2 h", "раз в 2 ч")]
    [InlineData("1d", "every 1 d", "раз в 1 д")]
    [InlineData("bad", "every bad", "раз в bad")]
    public void Time_intervals_are_formatted_in_words(string interval, string english, string russian)
    {
        TriggerCondition condition = Any(Source("time", interval: interval));

        Assert.Equal(english, WithCulture("en", () => CreateItem(condition).WhenText));
        Assert.Equal(russian, WithCulture("ru", () => CreateItem(condition).WhenText));
    }

    [Fact]
    public void Time_source_without_schedule_falls_back_to_its_type()
    {
        TriggerCondition condition = Any(Source("time"));

        Assert.Equal("time", CreateItem(condition).WhenText);
    }

    [Fact]
    public void Window_formats_open_and_closed_bounds_and_skips_empty_intervals()
    {
        TriggerCondition condition = Any(Source("documentSaved"));
        TriggerWindowSettings closed = new()
        {
            Intervals =
            [
                new TriggerWindowInterval { From = " 15:00 ", To = " 16:00 " },
                new TriggerWindowInterval(),
            ],
        };
        TriggerWindowSettings fromOnly = new()
        {
            Intervals = [new TriggerWindowInterval { From = "18:00" }],
        };
        TriggerWindowSettings untilOnly = new()
        {
            Intervals = [new TriggerWindowInterval { To = "13:00" }],
        };
        TriggerWindowSettings empty = new() { Intervals = [new TriggerWindowInterval()] };

        Assert.Equal(
            "after save · only from 15:00 to 16:00",
            WithCulture("en", () => CreateItem(condition, closed).WhenText));
        Assert.Equal(
            "после сохранения · только с 15:00 до 16:00",
            WithCulture("ru", () => CreateItem(condition, closed).WhenText));
        Assert.Equal(
            "after save · only from 18:00",
            WithCulture("en", () => CreateItem(condition, fromOnly).WhenText));
        Assert.Equal(
            "after save · only until 13:00",
            WithCulture("en", () => CreateItem(condition, untilOnly).WhenText));
        Assert.Equal("after save", WithCulture("en", () => CreateItem(condition, empty).WhenText));
        Assert.Equal("after save", WithCulture("en", () => CreateItem(condition).WhenText));
    }

    [Fact]
    public void Interval_source_and_multiple_windows_are_formatted_in_words()
    {
        TriggerCondition interval = Any(Source("time", interval: "90m"));
        TriggerWindowSettings windows = new()
        {
            Intervals =
            [
                new TriggerWindowInterval { From = "15:00", To = "16:00" },
                new TriggerWindowInterval { To = "13:00" },
                new TriggerWindowInterval { From = "18:00" },
            ],
        };
        TriggerCondition nested = All(
            Source("documentSaved"),
            Any(Source("time", timeOfDay: "18:00", days: ["Sat", "Sun"])));

        Assert.Equal("every 90 min", WithCulture("en", () => CreateItem(interval).WhenText));
        Assert.Equal(
            "after save and at 18:00 on weekends · only from 15:00 to 16:00, until 13:00, from 18:00",
            WithCulture("en", () => CreateItem(nested, windows).WhenText));
        Assert.Equal(
            "после сохранения и в 18:00 по выходным · только с 15:00 до 16:00, до 13:00, с 18:00",
            WithCulture("ru", () => CreateItem(nested, windows).WhenText));
    }

    [Fact]
    public void Checks_and_reports_are_formatted_in_words()
    {
        TriggerCondition condition = Any(Source("documentSaved"));
        IReadOnlyList<string> checks = ["all", "#Parameters", "DOC001", "SHRD*"];
        IReadOnlyList<TriggerReportDestination> report =
        [
            new() { Type = "local", Format = "json", Path = "%DOCUMENTS%/report.json" },
            new() { Type = "http", Format = "html", Url = "https://example.test/report" },
            new() { Type = "local", Path = "out.html" },
        ];

        Assert.Equal(
            "all checks, tag #Parameters, code DOC001, mask SHRD*",
            WithCulture("en", () => CreateItem(condition, checks: checks, report: report).ChecksText));
        Assert.Equal(
            "все проверки, тег #Parameters, код DOC001, маска SHRD*",
            WithCulture("ru", () => CreateItem(condition, checks: checks, report: report).ChecksText));
        Assert.Equal(
            "file JSON: %DOCUMENTS%/report.json; HTTP HTML: https://example.test/report; file HTML: out.html",
            WithCulture("en", () => CreateItem(condition, checks: checks, report: report).ReportText));
        Assert.Equal(
            "файл JSON: %DOCUMENTS%/report.json; HTTP HTML: https://example.test/report; файл HTML: out.html",
            WithCulture("ru", () => CreateItem(condition, checks: checks, report: report).ReportText));
    }

    [Fact]
    public void Checks_trim_values_recognize_masks_and_keep_empty_lists_empty()
    {
        TriggerCondition condition = Any(Source("documentSaved"));

        Assert.Equal(
            "all checks, tag #Wall, mask ARCH?, code DOC001",
            WithCulture("en", () => CreateItem(condition, checks: [" ALL ", " #Wall ", "ARCH?", " DOC001 "]).ChecksText));
        Assert.Equal(
            "all checks",
            WithCulture("en", () => CreateItem(condition, checks: ["all"]).ChecksText));
        Assert.Equal(
            "все проверки, тег #Wall, маска ARCH?, код DOC001",
            WithCulture("ru", () => CreateItem(condition, checks: [" ALL ", " #Wall ", "ARCH?", " DOC001 "]).ChecksText));
        Assert.Equal(string.Empty, CreateItem(condition, checks: []).ChecksText);
    }

    [Fact]
    public void Reports_use_defaults_and_trim_type_and_format()
    {
        TriggerCondition condition = Any(Source("documentSaved"));

        Assert.Equal(string.Empty, CreateItem(condition, report: []).ReportText);
        Assert.Equal(
            "file HTML: out.html",
            WithCulture("en", () => CreateItem(condition, report: [new() { Path = "out.html" }]).ReportText));
        Assert.Equal(
            "file JSON: out.json",
            WithCulture("en", () => CreateItem(condition, report: [new() { Type = " LOCAL ", Format = " json ", Path = "out.json" }]).ReportText));
        Assert.Equal(
            "HTTP CSV: https://example.test",
            WithCulture("ru", () => CreateItem(condition, report: [new() { Type = "http", Format = "csv", Url = "https://example.test" }]).ReportText));
        Assert.Equal(
            "ftp YAML: out.yaml",
            WithCulture("en", () => CreateItem(condition, report: [new() { Type = "ftp", Format = "yaml", Path = "out.yaml" }]).ReportText));
    }

    [Fact]
    public void Empty_document_formula_means_all_documents()
    {
        TriggerCondition condition = Any(Source("documentSaved"));

        Assert.Equal("all documents", WithCulture("en", () => CreateItem(condition).DocumentText));
        Assert.Equal("все документы", WithCulture("ru", () => CreateItem(condition).DocumentText));
        Assert.Equal("all documents", WithCulture("en", () => CreateItem(condition, documentFormula: "   ").DocumentText));
        Assert.Equal("все документы", WithCulture("ru", () => CreateItem(condition, documentFormula: "   ").DocumentText));
    }

    [Theory]
    [InlineData("property('IsFamilyDocument')")]
    [InlineData(@" property( ""IsFamilyDocument"" ) ")]
    [InlineData("property('IsFamilyDocument') == true")]
    [InlineData("property('IsFamilyDocument') != false")]
    [InlineData("((property('IsFamilyDocument')))")]
    public void Family_only_document_formulas_are_formatted_in_words(string formula)
    {
        TriggerCondition condition = Any(Source("documentSaved"));

        Assert.Equal("families only", WithCulture("en", () => CreateItem(condition, documentFormula: formula).DocumentText));
        Assert.Equal("только семейства", WithCulture("ru", () => CreateItem(condition, documentFormula: formula).DocumentText));
    }

    [Theory]
    [InlineData("!property('IsFamilyDocument')")]
    [InlineData(@" ! property( ""IsFamilyDocument"" ) ")]
    [InlineData("!(property('IsFamilyDocument'))")]
    [InlineData("property('IsFamilyDocument') == false")]
    [InlineData("property('IsFamilyDocument') != true")]
    [InlineData("((!property('IsFamilyDocument')))")]
    public void Except_family_document_formulas_are_formatted_in_words(string formula)
    {
        TriggerCondition condition = Any(Source("documentSaved"));

        Assert.Equal("all documents except families", WithCulture("en", () => CreateItem(condition, documentFormula: formula).DocumentText));
        Assert.Equal("только не семейства", WithCulture("ru", () => CreateItem(condition, documentFormula: formula).DocumentText));
    }

    [Fact]
    public void Document_formula_translates_known_properties_methods_and_operators()
    {
        TriggerCondition condition = Any(Source("documentSaved"));

        Assert.Equal(
            "by formula: title ≠ '' and not family document",
            WithCulture("en", () => CreateItem(condition, documentFormula: "property('Title') != '' & !property('IsFamilyDocument')").DocumentText));
        Assert.Equal(
            "по формуле: название ≠ '' и не семейный документ",
            WithCulture("ru", () => CreateItem(condition, documentFormula: "property('Title') != '' & !property('IsFamilyDocument')").DocumentText));
        Assert.Equal(
            "by formula: name = 'A' or file path = 'B' and not workshared model",
            WithCulture("en", () => CreateItem(condition, documentFormula: "property('Name') == 'A' | property('PathName') == 'B' && !property('IsWorkshared')").DocumentText));
        Assert.Equal(
            "по формуле: имя = 'A' или путь к файлу = 'B' и не общая модель",
            WithCulture("ru", () => CreateItem(condition, documentFormula: "property('Name') == 'A' | property('PathName') == 'B' && !property('IsWorkshared')").DocumentText));
        Assert.Equal(
            "by formula: title = '' or warnings",
            WithCulture("en", () => CreateItem(condition, documentFormula: "PROPERTY('title') == '' || method('GetWarnings')").DocumentText));
        Assert.Equal(
            "по формуле: название = '' или предупреждения",
            WithCulture("ru", () => CreateItem(condition, documentFormula: "PROPERTY('title') == '' || method('GetWarnings')").DocumentText));
    }

    [Fact]
    public void Document_formula_translates_generic_properties_methods_and_comparisons()
    {
        TriggerCondition condition = Any(Source("documentSaved"));

        Assert.Equal(
            "by formula: property 'Foo' = method 'Bar'",
            WithCulture("en", () => CreateItem(condition, documentFormula: "property('Foo') == method('Bar')").DocumentText));
        Assert.Equal(
            "по формуле: свойство «Foo» = метод «Bar»",
            WithCulture("ru", () => CreateItem(condition, documentFormula: "property('Foo') == method('Bar')").DocumentText));
        Assert.Equal(
            "by formula: name ≥ 'A' and name ≤ 'Z'",
            WithCulture("en", () => CreateItem(condition, documentFormula: "property('Name') >= 'A' & property('Name') <= 'Z'").DocumentText));
        Assert.Equal(
            "по формуле: имя ≥ 'A' и имя ≤ 'Z'",
            WithCulture("ru", () => CreateItem(condition, documentFormula: "property('Name') >= 'A' & property('Name') <= 'Z'").DocumentText));
    }

    private static TriggerCondition Any(params TriggerCondition[] children) => new() { Any = [.. children] };

    private static TriggerCondition All(params TriggerCondition[] children) => new() { All = [.. children] };

    private static TriggerCondition Source(
        string type,
        string? timeOfDay = null,
        string? interval = null,
        List<string>? days = null) =>
        new()
        {
            Type = type,
            TimeOfDay = timeOfDay,
            Interval = interval,
            Days = days,
        };

    private static TriggerItemViewModel CreateItem(
        TriggerCondition condition,
        TriggerWindowSettings? window = null,
        IReadOnlyList<string>? checks = null,
        IReadOnlyList<TriggerReportDestination>? report = null,
        string? documentFormula = null)
    {
        var trigger = new ResolvedTrigger(
            "Trigger",
            condition,
            checks ?? ["all"],
            documentFormula,
            false,
            TimeSpan.FromMinutes(15),
            report ?? [new TriggerReportDestination { Type = "local", Path = "%DOCUMENTS%/{doc}.html" }],
            IsActive: true,
            Window: window);
        return new TriggerItemViewModel(trigger, (_, _) => { });
    }

    private static T WithCulture<T>(string cultureName, Func<T> build)
    {
        CultureInfo previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
        try
        {
            return build();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
