namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Evaluates the condition tree of a trigger at a single event or time moment.</summary>
internal static class DiagnosticTriggerMatcher
{
    /// <summary>Determines whether an event satisfies the trigger condition tree.</summary>
    /// <param name="when">The compiled condition tree.</param>
    /// <param name="sources">The compiled trigger sources in traversal order.</param>
    /// <param name="eventSourceType">The type of the event that occurred.</param>
    /// <remarks>
    /// Event sources are satisfied only during their event; time sources are never satisfied by an
    /// event, so an all group that combines a time source with an event source cannot match.
    /// </remarks>
    public static bool TryMatchEvent(
        CompiledTriggerCondition when,
        IReadOnlyList<CompiledTriggerSource> sources,
        string eventSourceType) =>
        Evaluate(when, sourceIndex =>
        {
            CompiledTriggerSource source = sources[sourceIndex];
            return source.Schedule is null
                && string.Equals(source.Type, eventSourceType, StringComparison.Ordinal);
        });

    /// <summary>Determines whether a time tick satisfies the trigger condition tree.</summary>
    /// <param name="when">The compiled condition tree.</param>
    /// <param name="sources">The compiled trigger sources in traversal order.</param>
    /// <param name="isTimeDue">Tests whether a time source is due by its source index.</param>
    /// <remarks>
    /// A time source is satisfied only when it is due on this tick; event sources are never satisfied
    /// by a time tick, so an all group that combines a time source with an event source cannot match.
    /// </remarks>
    public static bool TryMatchTime(
        CompiledTriggerCondition when,
        IReadOnlyList<CompiledTriggerSource> sources,
        Func<int, bool> isTimeDue) =>
        Evaluate(when, sourceIndex =>
            sources[sourceIndex].Schedule is not null && isTimeDue(sourceIndex));

    private static bool Evaluate(CompiledTriggerCondition condition, Func<int, bool> isSatisfied)
    {
        if (condition.SourceIndex is { } sourceIndex)
            return isSatisfied(sourceIndex);
        if (condition.Mode is not { } mode) return false;
        if (mode == TriggerWhenMode.Any)
            return condition.Children.Any(child => Evaluate(child, isSatisfied));
        return condition.Children.All(child => Evaluate(child, isSatisfied));
    }
}
