using BenchmarkDotNet.Attributes;

namespace Revit.Linter.Benchmark.Benchmarks;

/// <summary>
/// Benchmarks the per-element feedback loop of <c>DiagnosticRunSteps.RunElement</c>.
/// </summary>
/// <remarks>
/// Production currently allocates a <c>DiagnosticFeedback</c> for a valid result and then enumerates
/// the shared one-element list through <c>IEnumerable&lt;T&gt;</c>. The benchmark mirrors those types
/// and compares that path with returning the shared list and indexing it.
/// </remarks>
public class ElementLoopAllocationBenchmarks
{
    /// <summary>Gets or sets the number of checked elements simulated by one operation.</summary>
    [Params(1_000, 10_000)]
    public int ElementCount { get; set; }

    /// <summary>Allocates a valid feedback and enumerates the result list through its interface.</summary>
    /// <returns>The number of findings; equal in both variants.</returns>
    [Benchmark(Baseline = true)]
    public int Before_ValidFeedbackAndForeach()
    {
        var findings = 0;
        for (var element = 0; element < ElementCount; element++)
        {
            IReadOnlyList<Feedback> feedbacks =
                Feedbacks.Of(new Feedback(FeedbackVerdict.Valid));
            foreach (Feedback feedback in feedbacks)
            {
                if (feedback.Verdict == FeedbackVerdict.NotValid)
                    findings++;
            }
        }

        return findings;
    }

    /// <summary>Reuses the shared valid list and walks it by index.</summary>
    /// <returns>The number of findings; equal in both variants.</returns>
    [Benchmark]
    public int After_SharedValidAndIndexedLoop()
    {
        var findings = 0;
        for (var element = 0; element < ElementCount; element++)
        {
            IReadOnlyList<Feedback> feedbacks = Feedbacks.Valid;
            for (var feedbackIndex = 0; feedbackIndex < feedbacks.Count; feedbackIndex++)
            {
                if (feedbacks[feedbackIndex].Verdict == FeedbackVerdict.NotValid)
                    findings++;
            }
        }

        return findings;
    }

    private enum FeedbackVerdict
    {
        Valid,
        NotValid,
    }

    private sealed record Feedback(
        FeedbackVerdict Verdict,
        Dictionary<string, object>? AdditionalMessageArguments = null,
        params object[] AdditionalTargetDependencies)
    {
        public static readonly Feedback ValidFeedback = new(FeedbackVerdict.Valid);
    }

    private static class Feedbacks
    {
        public static IReadOnlyList<Feedback> Valid { get; } = [Feedback.ValidFeedback];

        public static IReadOnlyList<Feedback> Of(Feedback feedback) =>
            feedback.Verdict == FeedbackVerdict.Valid ? Valid : [feedback];
    }
}
