using Revit.Linter.Presentation.Models;

namespace Revit.Linter.Presentation.Tests;

public sealed class AlertRequestTests
{
    [Fact]
    public void Severity_factories_create_the_matching_tone()
    {
        Assert.Equal(AlertSeverity.Info, AlertRequest.Info("id", AlertPlacement.Diagnostics, "Title", "Message").Severity);
        Assert.Equal(AlertSeverity.Success, AlertRequest.Success("id", AlertPlacement.Diagnostics, "Title", "Message").Severity);
        Assert.Equal(AlertSeverity.Warning, AlertRequest.Warning("id", AlertPlacement.Diagnostics, "Title", "Message").Severity);
        Assert.Equal(AlertSeverity.Error, AlertRequest.Error("id", AlertPlacement.Diagnostics, "Title", "Message").Severity);
    }

    [Fact]
    public void Fluent_actions_dismiss_and_not_dismissible_refine_the_request()
    {
        bool dismissed = false;
        bool actioned = false;
        AlertRequest request = AlertRequest.Warning("id", AlertPlacement.Diagnostics, "Title", "Message")
            .WithAction("Enable")
            .WithAction("Retry", () => actioned = true)
            .WithDismiss(() => dismissed = true)
            .NotDismissible();

        IReadOnlyList<AlertAction> actions = request.Actions ?? [];
        Assert.Equal(AlertSeverity.Warning, request.Severity);
        Assert.Equal(["Enable", "Retry"], actions.Select(action => action.Text));
        actions[1].Work!.Invoke();
        request.OnDismiss!.Invoke();
        Assert.True(actioned);
        Assert.True(dismissed);
        Assert.False(request.IsDismissible);
    }
}
