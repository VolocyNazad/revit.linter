using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.ConfigurationPath.Abstractions.Services;

/// <summary>
/// Persists a check state change and keeps the effective state of the check in step with the file.
/// </summary>
public interface IDiagnosticStateEditor
{
    /// <summary>
    /// Writes the effective state of a check and updates its runtime state.
    /// </summary>
    /// <param name="identity">The stable identity of the check.</param>
    /// <param name="state">The effective state shared by the catalog and the panes.</param>
    /// <param name="ruleType">The rule type that declared the check, or <see langword="null"/> for a built-in check.</param>
    /// <param name="configurationPath">The configuration file that declares the check.</param>
    /// <param name="isActive">Whether the check participates in execution.</param>
    /// <param name="severity">The severity of the findings the check reports.</param>
    /// <remarks>
    /// The runtime state changes only after the configuration write succeeds. A failed write leaves the
    /// shared state untouched so the panes and the next run keep the previous behavior.
    /// </remarks>
    void SetState(
        IDiagnosticIdentity identity,
        DiagnosticState state,
        DiagnosticRuleType? ruleType,
        string configurationPath,
        bool isActive,
        DiagnosticSeverity severity);

    /// <summary>
    /// Removes the built-in override of a check and restores its declared default state.
    /// </summary>
    /// <param name="identity">The stable identity of the built-in check.</param>
    /// <param name="state">The effective state shared by the catalog and the panes.</param>
    /// <remarks>
    /// The runtime state changes only after the override is removed successfully.
    /// </remarks>
    void ResetToDefaults(IDiagnosticIdentity identity, DiagnosticState state);
}
