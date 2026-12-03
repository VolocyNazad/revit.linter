using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Services;

namespace Revit.Linter.PreviewFeaturesPresenter.Tests;

/// <summary>
/// Covers the decision the batch makes before Revit opens anything: which selected files it checks and
/// which it leaves to the user.
/// </summary>
public sealed class BatchCheckPlanTests
{
    private static string Path(string name) => System.IO.Path.Combine(System.IO.Path.GetTempPath(), name);

    [Fact]
    public void Accepts_family_files_and_keeps_the_selected_order()
    {
        string door = Path("Door.rfa");
        string window = Path("Window.rfa");

        IReadOnlyList<BatchCheckFilePlan> plan = BatchCheckPlan.Create([window, door], []);

        Assert.Equal(2, plan.Count);
        Assert.Equal(window, plan[0].FilePath);
        Assert.Equal(door, plan[1].FilePath);
        Assert.All(plan, entry => Assert.Equal(BatchCheckSkipReason.None, entry.SkipReason));
    }

    [Fact]
    public void Refuses_a_file_that_is_not_a_family_document()
    {
        BatchCheckFilePlan entry = Assert.Single(BatchCheckPlan.Create([Path("Model.rvt")], []));

        Assert.Equal(BatchCheckSkipReason.NotFamilyDocument, entry.SkipReason);
    }

    [Fact]
    public void Leaves_a_file_that_is_already_open_to_the_user()
    {
        string door = Path("Door.rfa");

        BatchCheckFilePlan entry = Assert.Single(
            BatchCheckPlan.Create([door], [(door.ToUpperInvariant(), "Door")]));

        Assert.Equal(BatchCheckSkipReason.AlreadyOpen, entry.SkipReason);
    }

    [Fact]
    public void Leaves_a_file_out_when_another_document_with_its_name_is_open()
    {
        string selected = Path(System.IO.Path.Combine("Batch", "Door.rfa"));
        string open = Path("Door.rfa");

        BatchCheckFilePlan entry = Assert.Single(BatchCheckPlan.Create([selected], [(open, "Door")]));

        Assert.Equal(BatchCheckSkipReason.SameNameOpen, entry.SkipReason);
    }

    [Fact]
    public void A_file_name_that_does_not_match_the_open_title_is_checked()
    {
        string selected = Path(System.IO.Path.Combine("Batch", "Window.rfa"));
        string open = Path("Door.rfa");

        BatchCheckFilePlan entry = Assert.Single(BatchCheckPlan.Create([selected], [(open, "Door")]));

        Assert.Equal(BatchCheckSkipReason.None, entry.SkipReason);
    }

    [Fact]
    public void Keeps_one_entry_for_a_file_selected_twice()
    {
        string door = Path("Door.rfa");

        BatchCheckFilePlan entry = Assert.Single(BatchCheckPlan.Create([door, door], []));

        Assert.Equal(BatchCheckSkipReason.None, entry.SkipReason);
    }

    [Fact]
    public void Ignores_an_empty_path_and_the_family_extension_is_not_case_sensitive()
    {
        IReadOnlyList<BatchCheckFilePlan> plan = BatchCheckPlan.Create([" ", Path("Door.RFA")], []);

        BatchCheckFilePlan entry = Assert.Single(plan);
        Assert.EndsWith("Door.RFA", entry.FilePath, StringComparison.Ordinal);
        Assert.Equal(BatchCheckSkipReason.None, entry.SkipReason);
    }
}
