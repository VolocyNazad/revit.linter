using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Presentation.Tests;

public sealed class AlertViewModelTests
{
    [Fact]
    public void The_commands_run_the_work_of_the_buttons()
    {
        int dismissed = 0;
        int actioned = 0;
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Info, "Title", "Message", "Enable", IsDismissible: true),
            () => dismissed++,
            () => actioned++);

        Assert.True(viewModel.HasAction);
        Assert.True(viewModel.HasMessage);
        viewModel.ActionCommand.Execute(null);
        viewModel.DismissCommand.Execute(null);

        Assert.Equal(1, actioned);
        Assert.Equal(1, dismissed);
    }

    [Fact]
    public void An_alert_without_an_action_hides_the_action_button()
    {
        var viewModel = new AlertViewModel(
            new Alert("offer", AlertSeverity.Warning, "Title", "", ActionText: null, IsDismissible: false),
            () => { });

        Assert.False(viewModel.HasAction);
        Assert.False(viewModel.HasMessage);
        Assert.False(viewModel.IsDismissible);
    }

    [Fact]
    public void The_secondary_command_runs_its_work()
    {
        int answered = 0;
        var viewModel = new AlertViewModel(
            new Alert(
                "offer",
                AlertSeverity.Info,
                "Title",
                "Message",
                "Enable",
                IsDismissible: true,
                SecondaryActionText: "Decide later"),
            () => { },
            () => { },
            () => answered++);

        Assert.True(viewModel.HasSecondaryAction);
        viewModel.SecondaryActionCommand.Execute(null);

        Assert.Equal(1, answered);
    }
}
