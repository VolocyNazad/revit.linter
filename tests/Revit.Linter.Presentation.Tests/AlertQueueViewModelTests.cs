using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Presentation.Tests;

public sealed class AlertQueueViewModelTests
{
    [Fact]
    public void An_empty_queue_shows_no_alert()
    {
        AlertService service = new();
        AlertQueueViewModel queue = new(service, AlertPlacement.IgnoreList);

        queue.Refresh();

        Assert.False(queue.HasAlerts);
        Assert.Null(queue.CurrentAlert);
    }

    [Fact]
    public void A_single_alert_has_no_queue_navigation()
    {
        AlertService service = new();
        AlertQueueViewModel queue = new(service, AlertPlacement.Diagnostics);
        service.Show(new AlertRequest("one", AlertPlacement.Diagnostics, AlertSeverity.Info, "One", "Message"));
        queue.Refresh();

        Assert.True(queue.HasAlerts);
        Assert.Equal("One", queue.CurrentAlert!.Title);
        Assert.Null(queue.CurrentAlert.CounterText);
        Assert.False(queue.CurrentAlert.HasNavigation);
        Assert.False(queue.CurrentAlert.PreviousCommand.CanExecute(null));
        Assert.False(queue.CurrentAlert.NextCommand.CanExecute(null));
    }

    [Fact]
    public void The_arrows_switch_between_the_alerts_and_stop_at_the_edges()
    {
        AlertService service = new();
        AlertQueueViewModel queue = new(service, AlertPlacement.Diagnostics);
        Show(service, "first", AlertPlacement.Diagnostics, "First");
        Show(service, "second", AlertPlacement.Diagnostics, "Second");
        Show(service, "third", AlertPlacement.Diagnostics, "Third");
        queue.Refresh();

        Assert.Equal("1 / 3", queue.CurrentAlert!.CounterText);
        Assert.True(queue.CurrentAlert.HasNavigation);
        Assert.False(queue.CurrentAlert.PreviousCommand.CanExecute(null));
        Assert.True(queue.CurrentAlert.NextCommand.CanExecute(null));

        queue.CurrentAlert.NextCommand.Execute(null);
        Assert.Equal("Second", queue.CurrentAlert.Title);
        Assert.Equal("2 / 3", queue.CurrentAlert.CounterText);
        Assert.True(queue.CurrentAlert.PreviousCommand.CanExecute(null));
        Assert.True(queue.CurrentAlert.NextCommand.CanExecute(null));

        queue.CurrentAlert.NextCommand.Execute(null);
        Assert.Equal("Third", queue.CurrentAlert.Title);
        Assert.Equal("3 / 3", queue.CurrentAlert.CounterText);
        Assert.True(queue.CurrentAlert.PreviousCommand.CanExecute(null));
        Assert.False(queue.CurrentAlert.NextCommand.CanExecute(null));

        queue.CurrentAlert.PreviousCommand.Execute(null);
        Assert.Equal("Second", queue.CurrentAlert.Title);
    }

    [Fact]
    public void Handling_the_current_alert_brings_the_next_one_and_then_hides_the_bar()
    {
        AlertService service = new();
        AlertQueueViewModel queue = new(service, AlertPlacement.Diagnostics);
        Show(service, "first", AlertPlacement.Diagnostics, "First");
        Show(service, "second", AlertPlacement.Diagnostics, "Second");
        queue.Refresh();
        AlertViewModel current = queue.CurrentAlert ?? throw new InvalidOperationException();
        current.NextCommand.Execute(null);

        int changed = 0;
        queue.PropertyChanged += (_, _) => changed++;
        service.Dismiss("second");
        queue.Refresh();

        current = queue.CurrentAlert ?? throw new InvalidOperationException();
        Assert.Equal("First", current.Title);
        Assert.Null(current.CounterText);
        Assert.True(changed > 0);

        service.Dismiss("first");
        queue.Refresh();

        Assert.False(queue.HasAlerts);
        Assert.Null(queue.CurrentAlert);
    }

    [Fact]
    public void Replacing_the_same_identity_keeps_the_position_and_shows_the_latest_content()
    {
        AlertService service = new();
        AlertQueueViewModel queue = new(service, AlertPlacement.IgnoreList);
        Show(service, "config", AlertPlacement.IgnoreList, "Old");
        Show(service, "other", AlertPlacement.IgnoreList, "Other");
        queue.Refresh();
        AlertViewModel current = queue.CurrentAlert ?? throw new InvalidOperationException();
        current.NextCommand.Execute(null);
        current = queue.CurrentAlert ?? throw new InvalidOperationException();
        Assert.Equal("Other", current.Title);

        Show(service, "config", AlertPlacement.IgnoreList, "New");
        queue.Refresh();

        current = queue.CurrentAlert ?? throw new InvalidOperationException();
        Assert.Equal("Other", current.Title);
        Assert.Equal("2 / 2", current.CounterText);
        Assert.Equal(2, service.GetAlerts(AlertPlacement.IgnoreList).Count);

        current.PreviousCommand.Execute(null);
        current = queue.CurrentAlert ?? throw new InvalidOperationException();
        Assert.Equal("New", current.Title);
    }

    [Fact]
    public void A_new_alert_of_another_pane_does_not_enter_the_queue()
    {
        AlertService service = new();
        AlertQueueViewModel queue = new(service, AlertPlacement.IgnoreList);
        Show(service, "diagnostic", AlertPlacement.Diagnostics, "Diagnostics");
        queue.Refresh();

        Assert.False(queue.HasAlerts);

        Show(service, "ignore", AlertPlacement.IgnoreList, "Ignore list");
        queue.Refresh();

        AlertViewModel current = queue.CurrentAlert ?? throw new InvalidOperationException();
        Assert.Equal("Ignore list", current.Title);
        Assert.Null(current.CounterText);
    }

    private static void Show(AlertService service, string id, AlertPlacement placement, string title) =>
        service.Show(new AlertRequest(id, placement, AlertSeverity.Info, title, string.Empty));
}
