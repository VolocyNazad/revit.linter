namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Describes the conditions of a trigger and how they combine.</summary>
/// <remarks>
/// The legacy shorthand <c>mode</c>/<c>sources</c> combines a single level of sources. The recursive
/// <c>any</c>/<c>all</c> form allows nested groups; the two forms cannot be mixed in one <c>when</c>.
/// </remarks>
public sealed class TriggerWhen
{
    /// <summary>Gets the legacy combination mode: <c>any</c> or <c>all</c>.</summary>
    public string? Mode { get; init; }

    /// <summary>Gets the sources of the legacy shorthand form.</summary>
    public List<TriggerCondition>? Sources { get; init; }

    /// <summary>Gets nested conditions that are satisfied when at least one child is satisfied.</summary>
    public List<TriggerCondition>? Any { get; init; }

    /// <summary>Gets nested conditions that are satisfied when every child is satisfied.</summary>
    public List<TriggerCondition>? All { get; init; }
}
