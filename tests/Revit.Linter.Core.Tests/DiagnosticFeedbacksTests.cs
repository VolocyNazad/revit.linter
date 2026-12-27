using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.Core.Tests;

public sealed class DiagnosticFeedbacksTests
{
    [Fact]
    public void Valid_verdict_reuses_the_shared_valid_list()
    {
        IReadOnlyList<DiagnosticFeedback> feedbacks = DiagnosticFeedbacks.Of(DiagnosticVerdict.Valid);

        Assert.Same(DiagnosticFeedbacks.Valid, feedbacks);
    }

    [Fact]
    public void NotValid_verdict_becomes_one_finding()
    {
        IReadOnlyList<DiagnosticFeedback> feedbacks = DiagnosticFeedbacks.Of(DiagnosticVerdict.NotValid);

        DiagnosticFeedback feedback = Assert.Single(feedbacks);
        Assert.Equal(DiagnosticVerdict.NotValid, feedback.Verdict);
        Assert.Null(feedback.AdditionalMessageArguments);
    }

    [Fact]
    public void Valid_feedback_still_reuses_the_shared_valid_list()
    {
        IReadOnlyList<DiagnosticFeedback> feedbacks = DiagnosticFeedbacks.Of(DiagnosticFeedback.Valid);

        Assert.Same(DiagnosticFeedbacks.Valid, feedbacks);
    }

    [Fact]
    public void NotValid_feedback_keeps_its_arguments_and_is_returned_as_is()
    {
        Dictionary<string, object> arguments = new() { ["elementName"] = "Wall 1" };
        DiagnosticFeedback feedback = new(DiagnosticVerdict.NotValid, arguments)
        {
            MessageFormat = "Custom message",
        };

        IReadOnlyList<DiagnosticFeedback> feedbacks = DiagnosticFeedbacks.Of(feedback);

        Assert.Same(feedback, Assert.Single(feedbacks));
        Assert.Same(arguments, feedback.AdditionalMessageArguments);
        Assert.Equal("Custom message", feedback.MessageFormat);
    }
}
