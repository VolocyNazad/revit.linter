using Revit.Linter.DiagnosticTriggerConfiguration.Models;

namespace Revit.Linter.DiagnosticTriggers.Abstractions.Services;

/// <summary>Exposes the configured triggers to the Schedule pane and editor.</summary>
public interface ITriggerList
{
    /// <summary>Gets the resolved triggers of the file, including inactive entries.</summary>
    IReadOnlyList<ResolvedTrigger> GetConfiguredTriggers();

    /// <summary>Occurs after the trigger configuration changed, including after a write by this add-in.</summary>
    event EventHandler? Changed;

    /// <summary>Occurs after the trigger configuration changed outside this add-in.</summary>
    event EventHandler? ExternallyChanged;

    /// <summary>Creates an empty valid trigger configuration file when it does not exist.</summary>
    void EnsureConfigurationFile();

    /// <summary>Persists the explicit active flag of one trigger.</summary>
    /// <param name="triggerName">The trigger name as written in the file.</param>
    /// <param name="isActive">The new active flag.</param>
    void SetTriggerActive(string triggerName, bool isActive);

    /// <summary>Deletes one trigger from its configuration file.</summary>
    /// <param name="triggerName">The trigger name as written in the file.</param>
    void DeleteTrigger(string triggerName);
}
