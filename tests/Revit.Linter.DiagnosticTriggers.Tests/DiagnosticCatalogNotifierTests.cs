using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using System.Diagnostics.CodeAnalysis;
using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.Infrastructure.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;

namespace Revit.Linter
{
    /// <summary>Marker type for the fake localizer of the notifier tests.</summary>
    [SuppressMessage("SonarAnalyzer", "S2094", Justification = "Marker type for the fake localizer")]
    internal sealed class GlobalLocalizations;
}

namespace Revit.Linter.DiagnosticTriggers.Tests
{
    public sealed class DiagnosticCatalogNotifierTests
    {
        [Fact]
        public void Diagnostic_configuration_problems_are_shown_inline_in_the_diagnostics_pane()
        {
            FakeAlertService alerts = new();
            FakeDiagnosticProblemSource diagnostics = new();
            Harness harness = new(alerts, diagnostics);
            using DiagnosticCatalogNotifier notifier = harness.Create();

            diagnostics.SetProblems([
                new DiagnosticConfigurationFileProblem(
                    DiagnosticConfigurationFileProblemCode.FileUnreadable,
                    "diagnostics.config.yaml",
                    ["access denied"]),
            ]);

            AlertRequest? alert = alerts.Find("diagnostic-configuration-problems");
            Assert.NotNull(alert);
            Assert.Equal(AlertPlacement.Diagnostics, alert.Placement);
            Assert.Equal(AlertSeverity.Warning, alert.Severity);
            Assert.Equal("diagnosticConfiguration_fileProblems_title", alert.Title);
            Assert.Contains("diagnosticConfiguration_fileProblems_message", alert.Message, StringComparison.Ordinal);
            Assert.Contains("access denied", alert.Message, StringComparison.Ordinal);

            diagnostics.ClearProblems();

            Assert.Null(alerts.Find("diagnostic-configuration-problems"));
        }

        [Fact]
        public void Trigger_configuration_problems_are_shown_inline_in_the_schedule_pane()
        {
            FakeAlertService alerts = new();
            FakeTriggerProblemSource triggers = new();
            Harness harness = new(alerts, triggerProblems: triggers);
            using DiagnosticCatalogNotifier notifier = harness.Create();

            triggers.SetProblems(
                "Broken: plain message",
                [
                    new TriggerLoadProblem(
                        "Broken",
                        "plain message",
                        false,
                        Code: TriggerProblemCode.SkippedInvalidDocumentFormula,
                        Arguments: ["this is not ("]),
                ]);

            AlertRequest? alert = alerts.Find("trigger-configuration-problems");
            Assert.NotNull(alert);
            Assert.Equal(AlertPlacement.Triggers, alert.Placement);
            Assert.Equal(AlertSeverity.Warning, alert.Severity);
            Assert.Equal("triggerConfiguration_problems_title", alert.Title);
            Assert.Contains("diagnosticConfiguration_triggersProblems_message", alert.Message, StringComparison.Ordinal);
            Assert.Contains("triggerConfiguration_problem_SkippedInvalidDocumentFormula_message", alert.Message, StringComparison.Ordinal);
            Assert.Contains("Broken", alert.Message, StringComparison.Ordinal);
            Assert.Contains("this is not (", alert.Message, StringComparison.Ordinal);

            triggers.ClearProblems();

            Assert.Null(alerts.Find("trigger-configuration-problems"));
        }

        [Fact]
        public void External_trigger_change_alert_is_shown_only_while_the_configuration_has_no_problems()
        {
            FakeAlertService alerts = new();
            FakeTriggerProblemSource triggers = new();
            Harness harness = new(alerts, triggerProblems: triggers);
            using DiagnosticCatalogNotifier notifier = harness.Create();

            harness.TriggerList.NotifyExternallyChanged();

            AlertRequest? changed = alerts.Find("trigger-configuration-changed");
            Assert.NotNull(changed);
            Assert.Equal(AlertPlacement.Triggers, changed.Placement);

            alerts.Dismiss("trigger-configuration-changed");
            triggers.SetProblems(
                "Broken: plain message",
                [new TriggerLoadProblem("Broken", "plain message", false, Code: TriggerProblemCode.SkippedInvalidDocumentFormula)]);

            harness.TriggerList.NotifyExternallyChanged();

            Assert.Null(alerts.Find("trigger-configuration-changed"));
            Assert.NotNull(alerts.Find("trigger-configuration-problems"));
        }

        [Fact]
        public void Catalog_refresh_failure_is_an_inline_alert_and_a_later_catalog_change_clears_it()
        {
            FakeAlertService alerts = new();
            Harness harness = new(alerts);
            using DiagnosticCatalogNotifier notifier = harness.Create();

            harness.Catalog.RaiseRefreshFailed(new InvalidOperationException("broken catalog"));

            AlertRequest? failure = alerts.Find("diagnostic-configuration-refresh-failed");
            Assert.NotNull(failure);
            Assert.Equal(AlertPlacement.Diagnostics, failure.Placement);
            Assert.Equal(AlertSeverity.Error, failure.Severity);
            Assert.Equal("diagnosticCatalog_refreshFailed_title", failure.Title);
            Assert.Contains("diagnosticCatalog_refreshFailed_message", failure.Message, StringComparison.Ordinal);
            Assert.Contains("broken catalog", failure.Message, StringComparison.Ordinal);

            harness.Catalog.RaiseChanged(DiagnosticCatalogChangeOrigin.Manual);

            Assert.Null(alerts.Find("diagnostic-configuration-refresh-failed"));
        }

        [Fact]
        public void External_diagnostic_change_alert_is_shown_inline_in_the_diagnostics_pane()
        {
            FakeAlertService alerts = new();
            Harness harness = new(alerts);
            using DiagnosticCatalogNotifier notifier = harness.Create();

            harness.Catalog.RaiseChanged(DiagnosticCatalogChangeOrigin.ExternalFile);

            AlertRequest? changed = alerts.Find("diagnostic-configuration-changed");
            Assert.NotNull(changed);
            Assert.Equal(AlertPlacement.Diagnostics, changed.Placement);
            Assert.Equal(AlertSeverity.Info, changed.Severity);
            Assert.Equal("diagnosticCatalog_externalChange_title", changed.Title);
            Assert.Contains("diagnosticCatalog_externalChange_message", changed.Message, StringComparison.Ordinal);
        }

        private sealed class Harness
        {
            public Harness(
                FakeAlertService alerts,
                FakeDiagnosticProblemSource? diagnostics = null,
                FakeTriggerProblemSource? triggerProblems = null)
            {
                Alerts = alerts;
                Diagnostics = diagnostics ?? new FakeDiagnosticProblemSource();
                TriggerProblems = triggerProblems ?? new FakeTriggerProblemSource();
                TriggerList = new FakeTriggerList();
            }

            public FakeAlertService Alerts { get; }
            public FakeDiagnosticProblemSource Diagnostics { get; }
            public FakeTriggerProblemSource TriggerProblems { get; }
            public FakeTriggerList TriggerList { get; }
            public FakeCatalog Catalog { get; } = new();

            public DiagnosticCatalogNotifier Create() => new(
                Catalog,
                Alerts,
                NullLogger<DiagnosticCatalogNotifier>.Instance,
                new FakeLocalizer(),
                Diagnostics,
                Diagnostics,
                TriggerProblems,
                TriggerList);
        }

        private sealed class FakeDiagnosticProblemSource
            : IDiagnosticConfigurationProblemSource, IDiagnosticConfigurationParseErrorSource
        {
            public IReadOnlyList<DiagnosticConfigurationFileProblem> CurrentProblems { get; private set; } = [];
            public string? CurrentRuleError { get; private set; }
            public Exception? CurrentError { get; private set; }

            public event EventHandler? Changed;

            public void SetProblems(
                IReadOnlyList<DiagnosticConfigurationFileProblem> problems,
                string? ruleError = null,
                Exception? parseError = null)
            {
                CurrentProblems = problems;
                CurrentRuleError = ruleError;
                CurrentError = parseError;
                Changed?.Invoke(this, EventArgs.Empty);
            }

            public void ClearProblems() => SetProblems([]);
        }

        private sealed class FakeTriggerProblemSource : ITriggerConfigurationProblemSource
        {
            public string? CurrentProblems { get; private set; }
            public IReadOnlyList<TriggerLoadProblem> CurrentProblemDetails { get; private set; } = [];

            public event EventHandler<TriggerConfigurationProblemsChangedEventArgs>? Changed;

            public void SetProblems(string? currentProblems, IReadOnlyList<TriggerLoadProblem> problems)
            {
                CurrentProblems = currentProblems;
                CurrentProblemDetails = problems;
                Changed?.Invoke(this, new TriggerConfigurationProblemsChangedEventArgs(currentProblems, problems));
            }

            public void ClearProblems() => SetProblems(null, []);
        }

        private sealed class FakeTriggerList : ITriggerList
        {
            public event EventHandler? Changed { add => _ = value; remove => _ = value; }
            public event EventHandler? ExternallyChanged;

            public IReadOnlyList<ResolvedTrigger> GetConfiguredTriggers() => [];
            public void EnsureConfigurationFile() => _ = true;
            public void SetTriggerActive(string triggerName, bool isActive) => _ = (triggerName, isActive);
            public void DeleteTrigger(string triggerName) => _ = triggerName;
            public void NotifyExternallyChanged() => ExternallyChanged?.Invoke(this, EventArgs.Empty);
        }

        private sealed class FakeCatalog : IDiagnosticCatalog
        {
            public event EventHandler<DiagnosticCatalogChangedEventArgs>? Changed;
            public event EventHandler<DiagnosticCatalogRefreshFailedEventArgs>? RefreshFailed;

            public IDiagnosticCatalogSnapshotLease AcquireSnapshot() => throw new NotSupportedException();
            public void Refresh() => _ = true;

            public void RaiseChanged(DiagnosticCatalogChangeOrigin origin) =>
                Changed?.Invoke(this, new DiagnosticCatalogChangedEventArgs(2, origin));

            public void RaiseRefreshFailed(Exception exception) =>
                RefreshFailed?.Invoke(this, new DiagnosticCatalogRefreshFailedEventArgs(exception));
        }

        private sealed class FakeAlertService : IAlertService
        {
            private readonly List<AlertRequest> _requests = [];

            public event EventHandler? Changed;

            public IReadOnlyList<Alert> GetAlerts(AlertPlacement placement) =>
                [
                    .. _requests
                        .Where(request => request.Placement == placement)
                        .Select(request => new Alert(
                            request.Id,
                            request.Severity,
                            request.Title,
                            request.Message,
                            [.. (request.Actions ?? []).Select(action => action.Text)],
                            request.IsDismissible)),
                ];

            public void Show(AlertRequest request)
            {
                _requests.RemoveAll(existing => string.Equals(existing.Id, request.Id, StringComparison.Ordinal));
                _requests.Add(request);
                Changed?.Invoke(this, EventArgs.Empty);
            }

            public void Dismiss(string id)
            {
                _requests.RemoveAll(existing => string.Equals(existing.Id, id, StringComparison.Ordinal));
                Changed?.Invoke(this, EventArgs.Empty);
            }

            public void InvokeAction(string id, int actionIndex) => _ = (id, actionIndex);

            public AlertRequest? Find(string id) =>
                _requests.FirstOrDefault(request => string.Equals(request.Id, id, StringComparison.Ordinal));
        }

        private sealed class FakeLocalizer : IStringLocalizer<GlobalLocalizations>
        {
            public LocalizedString this[string name] => new(name, name);

            public LocalizedString this[string name, params object[] arguments] =>
                new(name, $"{name}: {string.Join(" | ", arguments)}");

            public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
        }
    }
}
