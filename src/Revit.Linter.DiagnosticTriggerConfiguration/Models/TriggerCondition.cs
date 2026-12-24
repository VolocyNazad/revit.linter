namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Describes a source or an <c>any</c>/<c>all</c> group of conditions of a trigger.</summary>
public sealed class TriggerCondition : TriggerSourceConfiguration
{
    /// <summary>Gets nested conditions that are satisfied when at least one child is satisfied.</summary>
    public List<TriggerCondition>? Any { get; init; }

    /// <summary>Gets nested conditions that are satisfied when every child is satisfied.</summary>
    public List<TriggerCondition>? All { get; init; }
}
