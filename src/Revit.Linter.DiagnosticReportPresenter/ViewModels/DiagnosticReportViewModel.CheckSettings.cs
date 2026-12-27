using Revit.Linter.Localization;
// Check settings actions shown in the finding menu: enable/disable, severity, open rule and reset.

using Microsoft.Extensions.Logging;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.DialogPresenter.Abstractions;
using IDotUnderstand;
using Revit.Linter.ThemeManaging.Controls;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

internal sealed partial class DiagnosticReportViewModel
{
    private static readonly DiagnosticSeverity[] SeverityOrder =
    [
        DiagnosticSeverity.Message,
        DiagnosticSeverity.Warning,
        DiagnosticSeverity.Error
    ];

    private FixViewModel? CreateCheckSettingsFix(DiagnosticReport report)
    {
        CheckRegistration? check = FindCheckRegistration(report);
        if (check is null) return null;

        return new FixViewModel
        {
            Icon = CreateCheckSettingsIcon(),
            Title = GetLocalizedString("checkSettings_title"),
            ChildrenFactory = () => CreateCheckSettingsItems(check)
        };
    }

    private CheckRegistration? FindCheckRegistration(DiagnosticReport report)
    {
        if (report.Target is Element)
        {
            if (!_elementRegistrationsByCode.TryGetValue(report.Code, out ElementDiagnosticRegistration? registration))
                return null;

            string? configurationPath = registration.ConfigurationPath;
            if (configurationPath is null || string.IsNullOrWhiteSpace(configurationPath))
                return null;

            return new CheckRegistration(
                registration.Identity, registration.State, registration.RuleType, configurationPath);
        }

        if (report.Target is Document)
        {
            if (!_documentRegistrationsByCode.TryGetValue(report.Code, out DocumentDiagnosticRegistration? registration))
                return null;

            string? configurationPath = registration.ConfigurationPath;
            if (configurationPath is null || string.IsNullOrWhiteSpace(configurationPath))
                return null;

            return new CheckRegistration(
                registration.Identity, registration.State, registration.RuleType, configurationPath);
        }

        return null;
    }

    private IReadOnlyList<FixViewModel> CreateCheckSettingsItems(CheckRegistration check)
    {
        List<FixViewModel> items =
        [
            new()
            {
                Title = GetLocalizedString("checkSettings_disableCheck_text"),
                TitleProvider = () => check.State.IsActive
                    ? GetLocalizedString("checkSettings_disableCheck_text")
                    : GetLocalizedString("checkSettings_enableCheck_text"),
                FixDelegate = cancellationToken => UpdateCheckStateAsync(
                    check, !check.State.IsActive, check.State.Severity, cancellationToken)
            }
        ];

        foreach (DiagnosticSeverity severity in SeverityOrder)
        {
            DiagnosticSeverity captured = severity;
            items.Add(new FixViewModel
            {
                Title = GetLocalizedString(
                    "checkSettings_severity_text",
                    DiagnosticSeverityLocalizations.GetString(captured.ToString())),
                IsCheckedProvider = () => check.State.Severity == captured,
                FixDelegate = cancellationToken => UpdateCheckStateAsync(
                    check, check.State.IsActive, captured, cancellationToken)
            });
        }

        items.Add(new FixViewModel
        {
            Title = GetLocalizedString("checkSettings_openRule_text"),
            FixDelegate = _ => OpenCheckConfigurationAsync(check)
        });

        if (check.RuleType is null)
        {
            items.Add(new FixViewModel
            {
                Title = GetLocalizedString("checkSettings_resetToDefaults_text"),
                FixDelegate = cancellationToken => ResetCheckToDefaultsAsync(check, cancellationToken)
            });
        }

        return items;
    }

    private async Task UpdateCheckStateAsync(
        CheckRegistration check,
        bool isActive,
        DiagnosticSeverity severity,
        CancellationToken cancellationToken)
    {
        if (check.State.IsActive == isActive && check.State.Severity == severity) return;

        bool wasActive = check.State.IsActive;
        DiagnosticSeverity previousSeverity = check.State.Severity;
        try
        {
            _diagnosticStateEditor.SetState(
                check.Identity,
                check.State,
                check.RuleType,
                check.ConfigurationPath,
                isActive,
                severity);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to persist the state of diagnostic {DiagnosticCode} to {ConfigurationPath}",
                check.Identity.Code,
                check.ConfigurationPath);
            await _dialog.Show(
                new DialogRequest(GetLocalizedString("checkSettings_saveFailed_message", exception.Message)),
                cancellationToken);
            return;
        }

        if (check.State.Severity != previousSeverity)
            UpdateReportSeverity(check.Identity.Code, check.State.Severity);
        if (wasActive != check.State.IsActive)
            _newDiagnosticOffer.Acknowledge([check.Identity.Code]);

        _logger.LogInformation(
            "Diagnostic {DiagnosticCode} settings changed from a finding: active {IsActive}, severity {Severity}",
            check.Identity.Code,
            check.State.IsActive,
            check.State.Severity);
    }

    private async Task ResetCheckToDefaultsAsync(CheckRegistration check, CancellationToken cancellationToken)
    {
        if (check.RuleType is not null) return;

        bool wasActive = check.State.IsActive;
        DiagnosticSeverity previousSeverity = check.State.Severity;
        try
        {
            _diagnosticStateEditor.ResetToDefaults(check.Identity, check.State);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to reset diagnostic {DiagnosticCode} to its default values",
                check.Identity.Code);
            await _dialog.Show(
                new DialogRequest(GetLocalizedString("checkSettings_resetFailed_message", exception.Message)),
                cancellationToken);
            return;
        }

        if (check.State.Severity != previousSeverity)
            UpdateReportSeverity(check.Identity.Code, check.State.Severity);
        if (wasActive != check.State.IsActive)
            _newDiagnosticOffer.Acknowledge([check.Identity.Code]);

        _logger.LogInformation(
            "Diagnostic {DiagnosticCode} was reset to its default values from a finding",
            check.Identity.Code);
    }

    private Task OpenCheckConfigurationAsync(CheckRegistration check)
    {
        if (_shellLauncher.Open(check.ConfigurationPath))
            _activityStream.Publish(new RuleConfigurationOpenedActivity(check.Identity.Code));
        return Task.CompletedTask;
    }

    private void UpdateReportSeverity(string code, DiagnosticSeverity severity)
    {
        bool changed = false;
        foreach (DiagnosticReportItemViewModel item in Collection)
        {
            if (item.Severity == severity
                || !string.Equals(item.Code, code, StringComparison.Ordinal))
                continue;

            item.Severity = severity;
            changed = true;
        }

        if (changed) RefreshFilters();
    }

    private static PathIcon CreateCheckSettingsIcon()
    {
        PathIcon icon = new() { Kind = IconKind.CogOutline };
        icon.SetResourceReference(PathIcon.ForegroundProperty, "LinterForegroundBrush");
        return icon;
    }

    private sealed record CheckRegistration(
        IDiagnosticIdentity Identity,
        DiagnosticState State,
        DiagnosticRuleType? RuleType,
        string ConfigurationPath);
}
