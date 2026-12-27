using Revit.Linter.DiagnosticListPresenter.Services;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.DiagnosticListPresenter.Tests;

public sealed class NewDiagnosticAlertFormatterTests
{
    [Fact]
    public void One_new_check_is_named_in_the_body_not_the_title()
    {
        DiagnosticAlertContent content = NewDiagnosticAlertFormatter.FormatOffer(
            [new("SHRD003", "Checks for mirrored family instances.")]);

        Assert.DoesNotContain("SHRD003", content.Title, StringComparison.Ordinal);
        Assert.DoesNotContain("Checks for mirrored family instances.", content.Title, StringComparison.Ordinal);
        string[] lines = Lines(content.Message);
        Assert.Equal(2, lines.Length);
        Assert.DoesNotContain("SHRD003", lines[0], StringComparison.Ordinal);
        Assert.Contains("SHRD003", lines[1], StringComparison.Ordinal);
        Assert.Contains("Checks for mirrored family instances.", lines[1], StringComparison.Ordinal);

        var viewModel = new AlertViewModel(
            new Alert("new-diagnostics", AlertSeverity.Info, content.Title, content.Message, [], IsDismissible: true),
            () => { });
        Assert.Equal(lines[0], viewModel.LeadMessage);
        Assert.Equal(lines[1], viewModel.VisibleListMessage);
        Assert.True(viewModel.HasListMessage);
        Assert.False(viewModel.HasHiddenLines);
    }

    [Fact]
    public void Several_new_checks_are_listed_under_the_status_line()
    {
        DiagnosticAlertContent content = NewDiagnosticAlertFormatter.FormatOffer(
        [
            new("SHRD003", "Checks for mirrored family instances."),
            new("SHRD004", "Checks whether views are placed on sheets."),
        ]);

        Assert.Contains("2", content.Title, StringComparison.Ordinal);
        Assert.DoesNotContain("SHRD003", content.Title, StringComparison.Ordinal);

        string[] lines = Lines(content.Message);
        Assert.Equal(3, lines.Length);
        Assert.DoesNotContain("SHRD003", lines[0], StringComparison.Ordinal);
        Assert.Contains("SHRD003", lines[1], StringComparison.Ordinal);
        Assert.Contains("Checks for mirrored family instances.", lines[1], StringComparison.Ordinal);
        Assert.Contains("SHRD004", lines[2], StringComparison.Ordinal);
        Assert.Contains("Checks whether views are placed on sheets.", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public void A_check_without_a_description_is_named_by_its_code()
    {
        DiagnosticAlertContent content = NewDiagnosticAlertFormatter.FormatOffer(
            [new("SHRD003", string.Empty)]);

        Assert.Contains("SHRD003", content.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("—", content.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("SHRD003", content.Title, StringComparison.Ordinal);
    }

    [Fact]
    public void More_than_three_new_checks_fold_in_the_alert()
    {
        DiagnosticAlertContent content = NewDiagnosticAlertFormatter.FormatOffer(
        [
            new("SHRD001", "First check."),
            new("SHRD002", "Second check."),
            new("SHRD003", "Third check."),
            new("SHRD004", "Fourth check."),
        ]);
        var viewModel = new AlertViewModel(
            new Alert("new-diagnostics", AlertSeverity.Info, content.Title, content.Message, [], IsDismissible: true),
            () => { });

        Assert.True(viewModel.HasHiddenLines);
        Assert.Equal("+1", viewModel.ExpanderText);
        Assert.DoesNotContain("SHRD004", viewModel.VisibleMessage, StringComparison.Ordinal);
        Assert.Contains("SHRD004", viewModel.ExpandedMessage, StringComparison.Ordinal);
        Assert.Contains("Fourth check.", viewModel.ExpandedMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Preview_offer_lists_one_check_and_several()
    {
        DiagnosticAlertContent one = NewDiagnosticAlertFormatter.FormatPreviewOffer(
            [new("SHRD003", "Checks for mirrored family instances.")]);
        DiagnosticAlertContent many = NewDiagnosticAlertFormatter.FormatPreviewOffer(
        [
            new("SHRD003", "Checks for mirrored family instances."),
            new("SHRD004", "Checks whether views are placed on sheets."),
        ]);

        Assert.DoesNotContain("SHRD003", one.Title, StringComparison.Ordinal);
        string[] oneLines = Lines(one.Message);
        Assert.Equal(2, oneLines.Length);
        Assert.Contains("SHRD003", oneLines[1], StringComparison.Ordinal);
        Assert.Contains("Checks for mirrored family instances.", oneLines[1], StringComparison.Ordinal);

        Assert.Contains("2", many.Title, StringComparison.Ordinal);
        string[] lines = Lines(many.Message);
        Assert.Equal(3, lines.Length);
        Assert.Contains("SHRD003", lines[1], StringComparison.Ordinal);
        Assert.Contains("SHRD004", lines[2], StringComparison.Ordinal);
    }

    [Fact]
    public void Preview_warning_lists_one_check_and_several()
    {
        DiagnosticAlertContent one = NewDiagnosticAlertFormatter.FormatPreviewWarning(
            [new("SHRD003", "Checks for mirrored family instances.")]);
        DiagnosticAlertContent many = NewDiagnosticAlertFormatter.FormatPreviewWarning(
        [
            new("SHRD003", "Checks for mirrored family instances."),
            new("SHRD004", "Checks whether views are placed on sheets."),
        ]);

        Assert.DoesNotContain("SHRD003", one.Title, StringComparison.Ordinal);
        string[] oneLines = Lines(one.Message);
        Assert.Equal(2, oneLines.Length);
        Assert.Contains("SHRD003", oneLines[1], StringComparison.Ordinal);
        Assert.Contains("Checks for mirrored family instances.", oneLines[1], StringComparison.Ordinal);

        Assert.Contains("2", many.Title, StringComparison.Ordinal);
        string[] lines = Lines(many.Message);
        Assert.Equal(3, lines.Length);
        Assert.Contains("SHRD003", lines[1], StringComparison.Ordinal);
        Assert.Contains("SHRD004", lines[2], StringComparison.Ordinal);
    }

    private static string[] Lines(string message) =>
        message.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries);
}
