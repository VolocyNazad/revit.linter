using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Presentation.Tests;

public sealed class AlertViewModelTests
{
    [Fact]
    public void The_buttons_run_the_work_of_the_alert()
    {
        int dismissed = 0;
        int actioned = 0;
        var viewModel = new AlertViewModel(
            new Alert(
                "offer",
                AlertSeverity.Info,
                "Title",
                "Message",
                ["Enable"],
                IsDismissible: true),
            () => dismissed++,
            _ => actioned++);

        Assert.True(viewModel.HasActions);
        Assert.True(viewModel.HasMessage);
        Assert.Equal("Enable", Assert.Single(viewModel.Actions).Text);
        viewModel.Actions[0].Command.Execute(null);
        viewModel.DismissCommand.Execute(null);

        Assert.Equal(1, actioned);
        Assert.Equal(1, dismissed);
    }

    [Fact]
    public void Each_action_passes_its_own_position()
    {
        int selected = -1;
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Info, "Title", "Message", ["First", "Second"], IsDismissible: true),
            () => { },
            index => selected = index);

        viewModel.Actions[1].Command.Execute(null);

        Assert.Equal(1, selected);
    }

    [Fact]
    public void An_alert_without_actions_shows_no_action_buttons()
    {
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Warning, "Title", "", [], IsDismissible: false),
            () => { });

        Assert.False(viewModel.HasActions);
        Assert.False(viewModel.HasMessage);
        Assert.False(viewModel.IsDismissible);
        Assert.Null(viewModel.CounterText);
    }

    [Fact]
    public void An_alert_with_one_line_shows_it_as_the_lead_without_a_list()
    {
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Info, "Title", "Message", [], IsDismissible: true),
            () => { });

        Assert.Equal("Message", viewModel.LeadMessage);
        Assert.Empty(viewModel.VisibleListMessage);
        Assert.False(viewModel.HasListMessage);
    }

    [Fact]
    public void The_queue_position_is_shown_when_other_alerts_wait()
    {
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Info, "Title", "Message", [], IsDismissible: true),
            () => { },
            counterText: "1 / 3");

        Assert.Equal("1 / 3", viewModel.CounterText);
        Assert.True(viewModel.HasNavigation);
        Assert.False(viewModel.PreviousCommand.CanExecute(null));
        Assert.False(viewModel.NextCommand.CanExecute(null));
        Assert.NotEmpty(viewModel.PreviousToolTip);
        Assert.NotEmpty(viewModel.NextToolTip);
    }

    [Fact]
    public void A_long_alert_message_shows_the_lead_and_three_causes_behind_an_expander()
    {
        string message = string.Join(
            "\n",
            "Lead sentence",
            "cause 1",
            "cause 2",
            "cause 3",
            "cause 4",
            "cause 5");
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Warning, "Title", message, [], IsDismissible: true),
            () => { });

        Assert.Equal(
            string.Join(Environment.NewLine, "Lead sentence", "cause 1", "cause 2", "cause 3"),
            viewModel.VisibleMessage);
        Assert.Equal("Lead sentence", viewModel.LeadMessage);
        Assert.Equal(
            string.Join(Environment.NewLine, "cause 1", "cause 2", "cause 3"),
            viewModel.VisibleListMessage);
        Assert.True(viewModel.HasListMessage);
        Assert.True(viewModel.HasHiddenLines);
        Assert.Equal("+2", viewModel.ExpanderText);
        Assert.Contains("\u2022 cause 1", viewModel.ExpandedMessage, StringComparison.Ordinal);
        Assert.Contains("\u2022 cause 5", viewModel.ExpandedMessage, StringComparison.Ordinal);
        Assert.NotEmpty(viewModel.ExpandListToolTip);
        Assert.False(viewModel.IsListExpanded);

        viewModel.ExpandListCommand.Execute(null);
        Assert.True(viewModel.IsListExpanded);

        viewModel.CollapseListCommand.Execute(null);
        Assert.False(viewModel.IsListExpanded);
    }

    [Fact]
    public void A_short_alert_message_is_not_folded()
    {
        string message = string.Join(
            "\n",
            "Lead sentence",
            "cause 1",
            "cause 2",
            "cause 3");
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Warning, "Title", message, [], IsDismissible: true),
            () => { });

        Assert.Equal(
            string.Join(Environment.NewLine, "Lead sentence", "cause 1", "cause 2", "cause 3"),
            viewModel.VisibleMessage);
        Assert.Equal("Lead sentence", viewModel.LeadMessage);
        Assert.Equal(
            string.Join(Environment.NewLine, "cause 1", "cause 2", "cause 3"),
            viewModel.VisibleListMessage);
        Assert.True(viewModel.HasListMessage);
        Assert.False(viewModel.HasHiddenLines);
        Assert.Empty(viewModel.ExpanderText);
        Assert.Empty(viewModel.ExpandedMessage);
    }

    [Fact]
    public void The_navigation_commands_switch_to_the_neighbouring_alerts()
    {
        int previous = 0;
        int next = 0;
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Info, "Title", "Message", [], IsDismissible: true),
            () => { },
            counterText: "2 / 3",
            previous: () => previous++,
            next: () => next++);

        Assert.True(viewModel.PreviousCommand.CanExecute(null));
        Assert.True(viewModel.NextCommand.CanExecute(null));
        viewModel.PreviousCommand.Execute(null);
        viewModel.NextCommand.Execute(null);

        Assert.Equal(1, previous);
        Assert.Equal(1, next);
    }
}
