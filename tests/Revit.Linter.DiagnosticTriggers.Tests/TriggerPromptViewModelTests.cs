using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggersPresenter.ViewModels;

namespace Revit.Linter.DiagnosticTriggers.Tests;

public sealed class TriggerPromptViewModelTests
{
    [Fact]
    public void Prompt_shows_the_document_and_triggers_and_commits_each_choice()
    {
        TriggerPromptViewModel viewModel = new(new TriggerPromptRequest(
            "Project.rvt", ["After save", "After synchronize"]));
        List<TriggerPromptChoice> choices = [];
        viewModel.ChoiceSelected += choices.Add;

        Assert.Contains("Project.rvt", viewModel.Message, StringComparison.Ordinal);
        Assert.NotEqual("message_format", viewModel.Message);
        Assert.NotEqual("triggers_label", viewModel.TriggersLabel);
        Assert.Equal(["After save", "After synchronize"], viewModel.TriggerNames);
        Assert.True(viewModel.AllowLater);

        viewModel.RunCommand.Execute(null);
        viewModel.LaterCommand.Execute(null);
        viewModel.SkipCommand.Execute(null);

        Assert.Equal(
            [TriggerPromptChoice.Run, TriggerPromptChoice.Later, TriggerPromptChoice.Skip],
            choices);
    }

    [Fact]
    public void Closing_prompt_hides_the_later_choice()
    {
        TriggerPromptViewModel viewModel = new(
            new TriggerPromptRequest("Project.rvt", ["Closing"], allowLater: false));

        Assert.False(viewModel.AllowLater);
        Assert.Contains("Closing", viewModel.TriggerNames);
    }

    [Fact]
    public void Prompt_updates_its_trigger_list_when_another_trigger_joins()
    {
        TriggerPromptRequest request = new("Project.rvt", ["After save"]);
        TriggerPromptViewModel viewModel = new(request);

        request.AddTrigger("After synchronize");

        Assert.Equal(["After save", "After synchronize"], viewModel.TriggerNames);
    }
}
