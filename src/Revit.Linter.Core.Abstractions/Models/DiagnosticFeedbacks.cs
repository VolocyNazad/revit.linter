namespace Revit.Linter.Core.Abstractions.Models;

/// <summary>Builds the result list an element diagnostic returns.</summary>
/// <remarks>
/// Most checks report one result per element, so the helpers keep the common path allocation-free:
/// a valid result returns the shared one-element list, and only a finding allocates.
/// </remarks>
public static class DiagnosticFeedbacks
{
    /// <summary>Gets the one-element list that reports a clean element, shared by every check.</summary>
    public static IReadOnlyList<DiagnosticFeedback> Valid { get; } = [DiagnosticFeedback.Valid];

    /// <summary>Wraps one result into the list an element diagnostic returns.</summary>
    /// <param name="feedback">The result of checking one element.</param>
    /// <returns>The shared valid list when the result is valid; otherwise a one-element list.</returns>
    /// <remarks>
    /// Use this overload when a finding carries additional data through
    /// <see cref="DiagnosticFeedback.AdditionalMessageArguments"/>,
    /// <see cref="DiagnosticFeedback.MessageFormat"/> or additional target dependencies, or when an
    /// existing <see cref="DiagnosticFeedback"/> is already available. When only the verdict is known,
    /// prefer <see cref="Of(DiagnosticVerdict)"/>: this overload already receives a constructed
    /// feedback, so a caller that builds <c>new DiagnosticFeedback(Valid)</c> allocates on every clean
    /// element before the object is discarded in favour of <see cref="Valid"/>.
    /// </remarks>
    public static IReadOnlyList<DiagnosticFeedback> Of(DiagnosticFeedback feedback) =>
        feedback.Verdict == DiagnosticVerdict.Valid ? Valid : [feedback];

    /// <summary>Builds the result list for a verdict that carries no additional data.</summary>
    /// <param name="verdict">The result of checking one element.</param>
    /// <returns>
    /// The shared valid list when <paramref name="verdict"/> is valid; otherwise a one-element list
    /// with a new finding.
    /// </returns>
    /// <remarks>
    /// Prefer this overload when the check only knows whether the target is valid or not; it passes
    /// the enum by value and returns <see cref="Valid"/> without allocating a
    /// <see cref="DiagnosticFeedback"/> on the clean path. Use <see cref="Of(DiagnosticFeedback)"/>
    /// instead when the finding needs message arguments, a message format or target dependencies.
    /// A diagnostic that first created a <see cref="DiagnosticFeedback"/> for the verdict allocated
    /// an object on every clean element, only for the feedback overload to discard it and return the
    /// shared valid list.
    /// </remarks>
    public static IReadOnlyList<DiagnosticFeedback> Of(DiagnosticVerdict verdict) =>
        verdict == DiagnosticVerdict.Valid ? Valid : [new DiagnosticFeedback(verdict)];
}
