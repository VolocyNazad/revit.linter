using System.Globalization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;
using Revit.Linter.Localization;

namespace Revit.Linter.DiagnosticTriggersPresenter.ViewModels;

/// <summary>Presents one configured trigger row in the trigger list.</summary>
[GenerateLocalizedProperties(typeof(TriggerListViewModel))]
internal sealed partial class TriggerItemViewModel : ObservableObject
{
    private static readonly DayOfWeek[] Weekdays =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
    ];

    private static readonly DayOfWeek[] Weekend = [DayOfWeek.Saturday, DayOfWeek.Sunday];

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    private static readonly Regex WhitespaceRegex = new(
        @"\s+", RegexOptions.CultureInvariant, RegexTimeout);

    private static readonly Regex PropertyCallRegex = new(
        @"property\(\s*['""](?<name>[^'""]+)['""]\s*\)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexTimeout);

    private static readonly Regex MethodCallRegex = new(
        @"method\(\s*['""](?<name>[^'""]+)['""]\s*\)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexTimeout);

    private readonly Action<TriggerItemViewModel, bool> _isActiveChanged;
    private readonly Func<TriggerItemViewModel, CancellationToken, Task>? _openConfiguration;
    private readonly Func<TriggerItemViewModel, CancellationToken, Task>? _openConfigurationWith;
    private readonly Func<TriggerItemViewModel, CancellationToken, Task>? _openConfigurationInNotepad;
    private readonly Func<TriggerItemViewModel, CancellationToken, Task>? _revealConfigurationInExplorer;
    private bool _isActive;

    public TriggerItemViewModel(
        ResolvedTrigger trigger,
        Action<TriggerItemViewModel, bool> isActiveChanged,
        Func<TriggerItemViewModel, CancellationToken, Task>? openConfiguration = null,
        Func<TriggerItemViewModel, CancellationToken, Task>? openConfigurationWith = null,
        Func<TriggerItemViewModel, CancellationToken, Task>? openConfigurationInNotepad = null,
        Func<TriggerItemViewModel, CancellationToken, Task>? revealConfigurationInExplorer = null)
    {
        _isActiveChanged = isActiveChanged;
        _openConfiguration = openConfiguration;
        _openConfigurationWith = openConfigurationWith;
        _openConfigurationInNotepad = openConfigurationInNotepad;
        _revealConfigurationInExplorer = revealConfigurationInExplorer;
        Name = trigger.Name;
        _isActive = trigger.IsActive;
        ConfigurationPath = trigger.ConfigurationPath;
        WhenText = FormatCondition(trigger.When) + FormatWindow(trigger.Window);
        DocumentText = FormatDocumentFilter(trigger.DocumentFormula);
        ChecksText = FormatChecks(trigger.Checks);
        ReportText = FormatReport(trigger.Report);
    }

    public string Name { get; }
    public string WhenText { get; }
    public string DocumentText { get; }
    public string ChecksText { get; }
    public string ReportText { get; }
    public string? ConfigurationPath { get; }
    public bool HasConfiguration => !string.IsNullOrWhiteSpace(ConfigurationPath);

    /// <summary>Gets the command that opens the trigger configuration in its associated application.</summary>
    [RelayCommand(CanExecute = nameof(HasConfiguration))]
    private Task OpenConfiguration(CancellationToken cancellationToken) =>
        _openConfiguration?.Invoke(this, cancellationToken) ?? Task.CompletedTask;

    /// <summary>Gets the command that opens the trigger configuration through the Windows "Open with" dialog.</summary>
    [RelayCommand(CanExecute = nameof(HasConfiguration))]
    private Task OpenConfigurationWith(CancellationToken cancellationToken) =>
        _openConfigurationWith?.Invoke(this, cancellationToken) ?? Task.CompletedTask;

    /// <summary>Gets the command that opens the trigger configuration in Notepad.</summary>
    [RelayCommand(CanExecute = nameof(HasConfiguration))]
    private Task OpenConfigurationInNotepad(CancellationToken cancellationToken) =>
        _openConfigurationInNotepad?.Invoke(this, cancellationToken) ?? Task.CompletedTask;

    /// <summary>Gets the command that shows the trigger configuration selected in File Explorer.</summary>
    [RelayCommand(CanExecute = nameof(HasConfiguration))]
    private Task RevealConfigurationInExplorer(CancellationToken cancellationToken) =>
        _revealConfigurationInExplorer?.Invoke(this, cancellationToken) ?? Task.CompletedTask;

    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value) return;
            _isActive = value;
            OnPropertyChanged();
            _isActiveChanged(this, value);
        }
    }

    private static string FormatCondition(TriggerCondition condition, bool nested = false)
    {
        if (condition.Any is not null)
            return FormatGroup(condition, any: true, nested);
        if (condition.All is not null)
            return FormatGroup(condition, any: false, nested);
        return FormatSource(condition);
    }

    private static string FormatGroup(TriggerCondition condition, bool any, bool nested)
    {
        List<TriggerCondition> children = [];
        CollectSameModeChildren(condition, any, children);
        string separator = " " + GetLocalizedString(any ? "when_condition_any" : "when_condition_all") + " ";
        string text = string.Join(
            separator,
            children.Select(child => FormatCondition(child, nested: true)));
        return nested && children.Count > 1 ? "(" + text + ")" : text;
    }

    private static void CollectSameModeChildren(
        TriggerCondition condition, bool any, List<TriggerCondition> children)
    {
        IReadOnlyList<TriggerCondition>? group = any ? condition.Any : condition.All;
        if (group is null)
        {
            children.Add(condition);
            return;
        }

        foreach (TriggerCondition child in group.Where(child => child is not null))
            CollectSameModeChildren(child, any, children);
    }

    private static string FormatSource(TriggerCondition condition)
    {
        string? configuredType = condition.Type;
        if (configuredType is null || string.IsNullOrWhiteSpace(configuredType)) return string.Empty;

        string type = configuredType;
        return type switch
        {
            "documentSaved" => GetLocalizedString("when_source_documentSaved"),
            "documentSynchronized" => GetLocalizedString("when_source_documentSynchronized"),
            "documentClosing" => GetLocalizedString("when_source_documentClosing"),
            "documentOpened" => GetLocalizedString("when_source_documentOpened"),
            "time" => FormatTimeSource(condition),
            _ => type,
        };
    }

    private static string FormatTimeSource(TriggerCondition condition)
    {
        if (condition.TimeOfDay is { } timeOfDay && !string.IsNullOrWhiteSpace(timeOfDay))
        {
            string text = GetLocalizedString("when_time_at", timeOfDay.Trim());
            string? days = FormatDays(condition.Days);
            return days is null ? text : text + " " + days;
        }

        if (condition.Interval is { } interval && !string.IsNullOrWhiteSpace(interval))
            return GetLocalizedString("when_time_every", FormatDuration(interval.Trim()));

        return condition.Type ?? string.Empty;
    }

    private static string FormatDuration(string text)
    {
        if (!TriggerDuration.TryParse(text, out TimeSpan duration)) return text;

        long seconds = (long)duration.TotalSeconds;
        if (seconds % 86400 == 0)
            return GetLocalizedString("when_duration_days", seconds / 86400);
        if (seconds % 3600 == 0)
            return GetLocalizedString("when_duration_hours", seconds / 3600);
        if (seconds % 60 == 0)
            return GetLocalizedString("when_duration_minutes", seconds / 60);
        return GetLocalizedString("when_duration_seconds", seconds);
    }

    private static string? FormatDays(IReadOnlyList<string>? days)
    {
        if (days is null || days.Count == 0) return null;
        if (!TriggerDays.TryParse(days, out IReadOnlyList<DayOfWeek> parsed))
            return GetLocalizedString("when_days_on", string.Join(", ", days));

        if (parsed.Count == 7) return null;
        if (ContainsSameDays(parsed, Weekdays)) return GetLocalizedString("when_days_weekdays");
        if (ContainsSameDays(parsed, Weekend)) return GetLocalizedString("when_days_weekends");

        string names = string.Join(
            ", ",
            parsed
                .OrderBy(day => ((int)day + 6) % 7)
                .Select(day => CultureInfo.CurrentUICulture.DateTimeFormat.GetAbbreviatedDayName(day)));
        return GetLocalizedString("when_days_on", names);
    }

    private static bool ContainsSameDays(
        IReadOnlyList<DayOfWeek> actual, IReadOnlyList<DayOfWeek> expected) =>
        actual.Count == expected.Count && expected.All(actual.Contains);

    private static string FormatWindow(TriggerWindowSettings? window)
    {
        if (window is null) return string.Empty;
        string[] intervals =
        [
            .. window.Intervals
                .Select(FormatWindowInterval)
                .Where(text => text.Length > 0),
        ];
        if (intervals.Length == 0) return string.Empty;

        return " · " + GetLocalizedString("when_window_prefix") + " " + string.Join(", ", intervals);
    }

    private static string FormatWindowInterval(TriggerWindowInterval interval)
    {
        string? from = interval.From is { } configuredFrom && !string.IsNullOrWhiteSpace(configuredFrom)
            ? configuredFrom.Trim()
            : null;
        string? to = interval.To is { } configuredTo && !string.IsNullOrWhiteSpace(configuredTo)
            ? configuredTo.Trim()
            : null;
        if (from is not null && to is not null)
            return GetLocalizedString("when_window_from_to", from, to);
        if (from is not null) return GetLocalizedString("when_window_from", from);
        if (to is not null) return GetLocalizedString("when_window_until", to);
        return string.Empty;
    }

    private static string FormatDocumentFilter(string? formula)
    {
        if (formula is null || string.IsNullOrWhiteSpace(formula))
            return GetLocalizedString("document_all");

        string normalized = NormalizeFormula(formula);
        if (IsFamiliesOnly(normalized))
            return GetLocalizedString("document_families");
        if (IsAllExceptFamilies(normalized))
            return GetLocalizedString("document_except_families");

        return GetLocalizedString("document_formula", FormatFormulaExpression(formula.Trim()));
    }

    private static string NormalizeFormula(string formula)
    {
        string compact = WhitespaceRegex.Replace(formula, string.Empty).Replace('"', '\'').ToLowerInvariant();
        return StripOuterParentheses(compact);
    }

    private static string StripOuterParentheses(string text)
    {
        while (text.Length >= 2 && text[0] == '(' && text[text.Length - 1] == ')')
        {
            int depth = 0;
            bool wrapsWhole = true;
            for (int index = 0; index < text.Length; index++)
            {
                if (text[index] == '(') depth++;
                else if (text[index] == ')') depth--;
                if (depth == 0 && index < text.Length - 1)
                {
                    wrapsWhole = false;
                    break;
                }
            }

            if (!wrapsWhole) break;
            text = text.Substring(1, text.Length - 2);
        }

        return text;
    }

    private static bool IsFamiliesOnly(string normalized) =>
        normalized is "property('isfamilydocument')"
            or "property('isfamilydocument')==true"
            or "property('isfamilydocument')!=false";

    private static bool IsAllExceptFamilies(string normalized) =>
        normalized is "!property('isfamilydocument')"
            or "!(property('isfamilydocument'))"
            or "property('isfamilydocument')==false"
            or "property('isfamilydocument')!=true";

    private static string FormatFormulaExpression(string formula)
    {
        string text = PropertyCallRegex.Replace(
            formula, match => FormatProperty(match.Groups["name"].Value));
        text = MethodCallRegex.Replace(
            text, match => FormatMethod(match.Groups["name"].Value));
        text = text.Replace("&&", "&").Replace("||", "|");
        text = text.Replace("&", " " + GetLocalizedString("document_and") + " ");
        text = text.Replace("|", " " + GetLocalizedString("document_or") + " ");
        text = text.Replace("!=", " ≠ ").Replace("==", " = ").Replace(">=", " ≥ ").Replace("<=", " ≤ ");
        text = text.Replace("!", " " + GetLocalizedString("document_not") + " ");
        return WhitespaceRegex.Replace(text, " ").Trim();
    }

    private static string FormatProperty(string name)
    {
        if (string.Equals(name, "IsFamilyDocument", StringComparison.OrdinalIgnoreCase))
            return GetLocalizedString("document_property_family");
        if (string.Equals(name, "Title", StringComparison.OrdinalIgnoreCase))
            return GetLocalizedString("document_property_title");
        if (string.Equals(name, "Name", StringComparison.OrdinalIgnoreCase))
            return GetLocalizedString("document_property_name");
        if (string.Equals(name, "PathName", StringComparison.OrdinalIgnoreCase))
            return GetLocalizedString("document_property_path");
        if (string.Equals(name, "IsWorkshared", StringComparison.OrdinalIgnoreCase))
            return GetLocalizedString("document_property_workshared");
        return GetLocalizedString("document_property_generic", name);
    }

    private static string FormatMethod(string name) =>
        string.Equals(name, "GetWarnings", StringComparison.OrdinalIgnoreCase)
            ? GetLocalizedString("document_method_warnings")
            : GetLocalizedString("document_method_generic", name);

    private static string FormatChecks(IReadOnlyList<string> checks) =>
        string.Join(", ", checks.Select(FormatCheck));

    private static string FormatCheck(string check)
    {
        string trimmed = check.Trim();
        if (trimmed.Length == 0) return check;
        if (string.Equals(trimmed, "all", StringComparison.OrdinalIgnoreCase))
            return GetLocalizedString("checks_all");
        if (trimmed[0] == '#')
            return GetLocalizedString("checks_tag", trimmed);
        return trimmed.IndexOf('*') >= 0 || trimmed.IndexOf('?') >= 0
            ? GetLocalizedString("checks_mask", trimmed)
            : GetLocalizedString("checks_code", trimmed);
    }

    private static string FormatReport(IReadOnlyList<TriggerReportDestination> report) =>
        string.Join("; ", report.Select(FormatReportDestination));

    private static string FormatReportDestination(TriggerReportDestination destination)
    {
        string? configuredType = destination.Type;
        string type = configuredType is null || string.IsNullOrWhiteSpace(configuredType)
            ? "local"
            : configuredType.Trim();
        string? configuredFormat = destination.Format;
        string format = (configuredFormat is null || string.IsNullOrWhiteSpace(configuredFormat)
            ? "html"
            : configuredFormat.Trim()).ToUpperInvariant();
        string target = string.Equals(type, "http", StringComparison.OrdinalIgnoreCase)
            ? destination.Url ?? string.Empty
            : destination.Path ?? string.Empty;
        if (string.Equals(type, "local", StringComparison.OrdinalIgnoreCase))
            return GetLocalizedString("report_local", format, target);
        if (string.Equals(type, "http", StringComparison.OrdinalIgnoreCase))
            return GetLocalizedString("report_http", format, target);
        return $"{type} {format}: {target}";
    }
}
