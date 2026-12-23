namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Describes one node of the compiled condition tree of a trigger.</summary>
/// <param name="Mode">The group mode, or <see langword="null"/> for a source leaf.</param>
/// <param name="SourceIndex">The index of the source in the flat source list, or <see langword="null"/> for a group.</param>
/// <param name="Children">The child conditions of a group.</param>
internal sealed record CompiledTriggerCondition(
    TriggerWhenMode? Mode,
    int? SourceIndex,
    IReadOnlyList<CompiledTriggerCondition> Children)
{
    /// <summary>Creates a group condition.</summary>
    /// <param name="mode">The group mode.</param>
    /// <param name="children">The child conditions.</param>
    public static CompiledTriggerCondition Group(
        TriggerWhenMode mode, IReadOnlyList<CompiledTriggerCondition> children) =>
        new(mode, null, children);

    /// <summary>Creates a source leaf condition.</summary>
    /// <param name="sourceIndex">The index of the source in the flat source list.</param>
    public static CompiledTriggerCondition Source(int sourceIndex) =>
        new(null, sourceIndex, []);
}
