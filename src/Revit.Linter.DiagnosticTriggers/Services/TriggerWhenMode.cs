namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>How the sources of a trigger combine.</summary>
internal enum TriggerWhenMode
{
    /// <summary>The trigger fires when at least one source is satisfied.</summary>
    Any,

    /// <summary>The trigger fires only when every source is satisfied.</summary>
    All,
}
