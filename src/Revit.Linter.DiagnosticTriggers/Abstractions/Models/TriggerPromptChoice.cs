namespace Revit.Linter.DiagnosticTriggers.Abstractions.Models;

/// <summary>Describes what the user can answer to a trigger confirmation prompt.</summary>
public enum TriggerPromptChoice
{
    /// <summary>Run the triggered checks now.</summary>
    Run,

    /// <summary>Ask again after the snooze duration.</summary>
    Later,

    /// <summary>Do not run the triggered checks.</summary>
    Skip,
}
