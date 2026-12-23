using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using System.Windows.Threading;
using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using System.Globalization;

namespace Revit.Linter.Infrastructure.Services;

internal sealed class DiagnosticCatalogNotifier : IDisposable
{
    private const string DiagnosticChangeAlertId = "diagnostic-configuration-changed";
    private const string TriggerChangeAlertId = "trigger-configuration-changed";

    private readonly IDiagnosticCatalog _catalog;
    private readonly IServiceProvider _serviceProvider;
    private readonly IAlertService _alertService;
    private readonly ILogger<DiagnosticCatalogNotifier> _logger;
    private readonly IStringLocalizer<GlobalLocalizations> _localizer;
    private readonly IDiagnosticConfigurationProblemSource _problemSource;
    private readonly IDiagnosticConfigurationParseErrorSource _parseErrorSource;
    private readonly ITriggerConfigurationProblemSource _triggerProblemSource;
    private readonly ITriggerList _triggerList;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly Lock _sync = new();
    private string? _lastError;
    private bool _disposed;

    public DiagnosticCatalogNotifier(
        IDiagnosticCatalog catalog,
        IServiceProvider serviceProvider,
        IAlertService alertService,
        ILogger<DiagnosticCatalogNotifier> logger,
        IStringLocalizer<GlobalLocalizations> localizer,
        IDiagnosticConfigurationProblemSource problemSource,
        IDiagnosticConfigurationParseErrorSource parseErrorSource,
        ITriggerConfigurationProblemSource triggerProblemSource,
        ITriggerList triggerList)
    {
        _catalog = catalog;
        _serviceProvider = serviceProvider;
        _alertService = alertService;
        _logger = logger;
        _localizer = localizer;
        _problemSource = problemSource;
        _parseErrorSource = parseErrorSource;
        _triggerProblemSource = triggerProblemSource;
        _triggerList = triggerList;
        _catalog.Changed += Catalog_Changed;
        _catalog.RefreshFailed += Catalog_RefreshFailed;

        // Every configuration problem is published through the same state object, so one subscription
        // shows the parse failure, the structured file problems and the skipped-rule summary together.
        _problemSource.Changed += ConfigurationProblemsChanged;
        _triggerProblemSource.Changed += TriggerProblemsChanged;
        _triggerList.ExternallyChanged += TriggerConfigurationExternallyChanged;

        ShowCurrentProblems(_triggerProblemSource.CurrentProblems, _triggerProblemSource.CurrentProblemDetails);
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
        }

        _catalog.Changed -= Catalog_Changed;
        _catalog.RefreshFailed -= Catalog_RefreshFailed;
        _problemSource.Changed -= ConfigurationProblemsChanged;
        _triggerProblemSource.Changed -= TriggerProblemsChanged;
        _triggerList.ExternallyChanged -= TriggerConfigurationExternallyChanged;
    }

    private void Catalog_Changed(object? sender, DiagnosticCatalogChangedEventArgs args)
    {
        lock (_sync)
        {
            if (_disposed) return;
            _lastError = null;
        }

        if (args.Origin == DiagnosticCatalogChangeOrigin.ExternalFile &&
            _problemSource.CurrentRuleError is null &&
            _problemSource.CurrentProblems.Count == 0 &&
            _parseErrorSource.CurrentError is null)
            ShowConfigurationChangeAlert(
                DiagnosticChangeAlertId,
                AlertPlacement.Diagnostics,
                _localizer["diagnosticCatalog_externalChange_title"],
                _localizer["diagnosticCatalog_externalChange_message", FormatChangeDate()]);
    }

    private void Catalog_RefreshFailed(object? sender, DiagnosticCatalogRefreshFailedEventArgs args)
    {
        string errorKey = $"{args.Exception.GetType().FullName}:{args.Exception.Message}";
        lock (_sync)
        {
            if (_disposed || string.Equals(_lastError, errorKey, StringComparison.Ordinal)) return;
            _lastError = errorKey;
        }

        ShowMessage(_localizer["diagnosticCatalog_refreshFailed_message", args.Exception.Message]);
    }

    private void ConfigurationProblemsChanged(object? sender, EventArgs args)
    {
        lock (_sync)
            if (_disposed) return;

        ShowCurrentProblems(_triggerProblemSource.CurrentProblems, _triggerProblemSource.CurrentProblemDetails);
    }

    private void TriggerProblemsChanged(object? sender, TriggerConfigurationProblemsChangedEventArgs args)
    {
        lock (_sync)
            if (_disposed) return;

        ShowCurrentProblems(args.CurrentProblems, args.Problems);
    }

    private void TriggerConfigurationExternallyChanged(object? sender, EventArgs args)
    {
        lock (_sync)
            if (_disposed) return;

        ShowConfigurationChangeAlert(
            TriggerChangeAlertId,
            AlertPlacement.Triggers,
            _localizer["triggerConfiguration_externalChange_title"],
            _localizer["triggerConfiguration_externalChange_message", FormatChangeDate()]);
    }

    private static string FormatChangeDate() =>
        DateTimeOffset.Now.ToString("g", CultureInfo.CurrentUICulture);

    private void ShowConfigurationChangeAlert(
        string id,
        AlertPlacement placement,
        string title,
        string message)
    {
        if (_dispatcher.HasShutdownStarted) return;
        _ = _dispatcher.InvokeAsync(() =>
        {
            try
            {
                // The same identity replaces an unread change alert of this configuration, so the pane
                // keeps one notification and shows the latest change.
                _alertService.Show(new AlertRequest(id, placement, AlertSeverity.Info, title, message));
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to show a configuration change notification");
            }
        });
    }

    private void ShowCurrentProblems(
        string? triggerError,
        IReadOnlyList<TriggerLoadProblem>? triggerProblems = null)
    {
        List<string> sections = [];

        if (_parseErrorSource.CurrentError is { } parseError)
            sections.Add(_localizer["userDiagnosticConfiguration_parseFailed_message", parseError.Message]);

        IReadOnlyList<DiagnosticConfigurationFileProblem> problems = _problemSource.CurrentProblems;
        if (problems.Count > 0)
        {
            string details = string.Join(
                Environment.NewLine, problems.Select(FormatProblem));
            sections.Add(_localizer["diagnosticConfiguration_fileProblems_message", details]);
        }

        if (_problemSource.CurrentRuleError is { } ruleError)
            sections.Add(_localizer["diagnosticConfiguration_rulesSkipped_message", ruleError]);

        string? formattedTriggerError = triggerProblems is { Count: > 0 }
            ? string.Join(Environment.NewLine, triggerProblems.Select(FormatTriggerProblem))
            : triggerError;
        if (formattedTriggerError is not null)
            sections.Add(_localizer["diagnosticConfiguration_triggersProblems_message", formattedTriggerError]);

        if (sections.Count > 0)
            ShowMessage(string.Join(Environment.NewLine + Environment.NewLine, sections));
    }

    private string FormatTriggerProblem(TriggerLoadProblem problem)
    {
        string message;
        if (problem.Code == TriggerProblemCode.None)
        {
            message = problem.Message;
        }
        else
        {
            string key = $"triggerConfiguration_problem_{problem.Code}_message";
            object[] arguments = (problem.Arguments ?? []).Cast<object>().ToArray();
            message = arguments.Length == 0 ? _localizer[key] : _localizer[key, arguments];
        }

        return string.IsNullOrWhiteSpace(problem.TriggerName)
            ? message
            : $"{problem.TriggerName}: {message}";
    }

    private string FormatProblem(DiagnosticConfigurationFileProblem problem) => problem.Code switch
    {
        DiagnosticConfigurationFileProblemCode.FileEmpty =>
            _localizer["diagnosticConfiguration_fileEmpty_message", problem.FileName],
        DiagnosticConfigurationFileProblemCode.VersionNewer =>
            _localizer[
                "diagnosticConfiguration_fileVersionNewer_message",
                problem.FileName,
                problem.Arguments[0],
                problem.Arguments[1]],
        DiagnosticConfigurationFileProblemCode.VersionUnsupported =>
            _localizer[
                "diagnosticConfiguration_fileVersionUnsupported_message",
                problem.FileName,
                problem.Arguments[0],
                problem.Arguments[1]],
        DiagnosticConfigurationFileProblemCode.FileUnreadable =>
            _localizer[
                "diagnosticConfiguration_fileUnreadable_message",
                problem.FileName,
                problem.Arguments[0]],
        DiagnosticConfigurationFileProblemCode.EmptyRule =>
            _localizer["diagnosticConfiguration_emptyRule_message", problem.FileName],
        _ => _localizer["diagnosticConfiguration_fileUnreadable_message", problem.FileName, problem.Code.ToString()],
    };

    private void ShowMessage(string content)
    {
        if (_dispatcher.HasShutdownStarted) return;
        _ = _dispatcher.InvokeAsync(() =>
        {
            try
            {
                _ = _serviceProvider.GetRequiredService<IDialog>().Show(new DialogRequest(content));
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to show a diagnostic catalog notification");
            }
        });
    }
}
