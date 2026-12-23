namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Describes one configured trigger.</summary>
public sealed class TriggerConfiguration : TriggerSettings
{
    /// <summary>Gets the trigger name shown to the user in the confirmation prompt and logs.</summary>
    public string? Name { get; init; }
}
