using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;

namespace Revit.Linter.Presentation.Tests;

public sealed class AlertServiceTests
{
    [Fact]
    public void Each_pane_gets_only_its_own_alerts()
    {
        var service = new AlertService();

        service.Show(new AlertRequest("first", AlertPlacement.Diagnostics, AlertSeverity.Info, "First", ""));
        service.Show(new AlertRequest("second", AlertPlacement.DiagnosticReport, AlertSeverity.Warning, "Second", ""));

        Assert.Equal(
            new[] { "first" },
            service.GetAlerts(AlertPlacement.Diagnostics).Select(alert => alert.Id));
        Assert.Equal(
            new[] { "second" },
            service.GetAlerts(AlertPlacement.DiagnosticReport).Select(alert => alert.Id));
        Assert.Empty(service.GetAlerts(AlertPlacement.FixReport));
    }

    [Fact]
    public void The_same_identity_replaces_the_alert_in_place()
    {
        var service = new AlertService();
        service.Show(new AlertRequest("offer", AlertPlacement.Diagnostics, AlertSeverity.Info, "One", ""));
        service.Show(new AlertRequest("other", AlertPlacement.Diagnostics, AlertSeverity.Info, "Other", ""));

        service.Show(new AlertRequest("offer", AlertPlacement.Diagnostics, AlertSeverity.Warning, "Two", ""));

        Assert.Equal(
            new[] { "offer", "other" },
            service.GetAlerts(AlertPlacement.Diagnostics).Select(alert => alert.Id));
        Assert.Equal("Two", service.GetAlerts(AlertPlacement.Diagnostics)[0].Title);
        Assert.Equal(AlertSeverity.Warning, service.GetAlerts(AlertPlacement.Diagnostics)[0].Severity);
    }

    [Fact]
    public void Dismiss_removes_the_alert_and_runs_the_close_work()
    {
        var service = new AlertService();
        int dismissed = 0;
        service.Show(new AlertRequest(
            "offer", AlertPlacement.Diagnostics, AlertSeverity.Info, "Offer", "", OnDismiss: () => dismissed++));

        service.Dismiss("offer");

        Assert.Empty(service.GetAlerts(AlertPlacement.Diagnostics));
        Assert.Equal(1, dismissed);
    }

    [Fact]
    public void InvokeAction_removes_the_alert_before_the_action_runs()
    {
        var service = new AlertService();
        bool gone = false;
        int ran = 0;
        service.Show(new AlertRequest(
            "offer",
            AlertPlacement.Diagnostics,
            AlertSeverity.Info,
            "Offer",
            "",
            Actions:
            [
                new AlertAction("Enable", () =>
                {
                    gone = service.GetAlerts(AlertPlacement.Diagnostics).Count == 0;
                    ran++;
                }),
            ]));

        service.InvokeAction("offer", 0);

        Assert.True(gone);
        Assert.Equal(1, ran);
        Assert.Empty(service.GetAlerts(AlertPlacement.Diagnostics));
    }

    [Fact]
    public void InvokeAction_selects_the_requested_button()
    {
        var service = new AlertService();
        int first = 0;
        int second = 0;
        service.Show(new AlertRequest(
            "offer",
            AlertPlacement.Diagnostics,
            AlertSeverity.Info,
            "Offer",
            "",
            Actions:
            [
                new AlertAction("First", () => first++),
                new AlertAction("Second", () => second++),
            ]));

        service.InvokeAction("offer", 1);

        Assert.Equal(0, first);
        Assert.Equal(1, second);
    }

    [Fact]
    public void InvokeAction_without_work_only_hides_the_alert()
    {
        var service = new AlertService();
        service.Show(new AlertRequest(
            "offer",
            AlertPlacement.Diagnostics,
            AlertSeverity.Info,
            "Offer",
            "",
            Actions: [new AlertAction("Later")]));

        service.InvokeAction("offer", 0);

        Assert.Empty(service.GetAlerts(AlertPlacement.Diagnostics));
    }

    [Fact]
    public void Dismiss_of_a_missing_alert_changes_nothing()
    {
        var service = new AlertService();
        int changes = 0;
        service.Changed += (_, _) => changes++;

        service.Dismiss("unknown");

        Assert.Equal(0, changes);
    }
}
