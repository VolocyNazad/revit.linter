using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Infrastructure.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;

namespace Revit.Linter.DiagnosticTriggers.Tests
{
    public sealed class FormulaCompilationNotifierTests
    {
        [Fact]
        public void Notify_shows_one_inline_alert_in_the_diagnostics_pane()
        {
            FakeAlertService alerts = new();
            FormulaCompilationNotifier notifier = new(
                alerts,
                new FakeLocalizer(),
                NullLogger<FormulaCompilationNotifier>.Instance);

            notifier.Notify();
            notifier.Notify();

            AlertRequest alert = Assert.Single(alerts.Requests);
            Assert.Equal("formula-compilation-failed", alert.Id);
            Assert.Equal(AlertPlacement.Diagnostics, alert.Placement);
            Assert.Equal(AlertSeverity.Warning, alert.Severity);
            Assert.Equal("formulaCompilation_failed_title", alert.Title);
            Assert.Equal("formulaCompilation_failed_message", alert.Message);
        }

        private sealed class FakeAlertService : IAlertService
        {
            public List<AlertRequest> Requests { get; } = [];

            public event EventHandler? Changed;

            public IReadOnlyList<Alert> GetAlerts(AlertPlacement placement) => [];

            public void Show(AlertRequest request)
            {
                Requests.Add(request);
                Changed?.Invoke(this, EventArgs.Empty);
            }

            public void Dismiss(string id) => _ = id;

            public void InvokeAction(string id, int actionIndex) => _ = (id, actionIndex);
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
