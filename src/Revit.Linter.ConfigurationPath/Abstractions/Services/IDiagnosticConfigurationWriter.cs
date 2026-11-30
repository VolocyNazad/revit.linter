using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.ConfigurationPath.Abstractions.Services;

/// <summary>Persists diagnostic state changes into the configuration file the diagnostic came from.</summary>
public interface IDiagnosticConfigurationWriter
{
    /// <summary>
    /// Writes the effective state of one diagnostic into the configuration file that declared it.
    /// </summary>
    /// <param name="path">The configuration file path reported by the diagnostic registration.</param>
    /// <param name="code">The stable diagnostic code.</param>
    /// <param name="ruleType">The rule type of the diagnostic.</param>
    /// <param name="isActive">Whether the diagnostic participates in execution.</param>
    /// <param name="severity">The severity of the findings the diagnostic reports.</param>
    /// <param name="isHidden">Whether the diagnostic is hidden from the interface, execution and reports.</param>
    /// <remarks>
    /// A built-in override that does not exist yet is appended at the end of the rule list under the
    /// <c># Built-in overrides</c> marker. Comments, key order and the byte order mark are preserved.
    /// </remarks>
    void UpdateState(
        string path,
        string code,
        DiagnosticRuleType ruleType,
        bool isActive,
        DiagnosticSeverity severity,
        bool isHidden);

    /// <summary>
    /// Writes the effective state of several diagnostics into one configuration file in one write.
    /// </summary>
    /// <param name="path">The configuration file path shared by the diagnostics.</param>
    /// <param name="updates">The diagnostics whose state changes must be persisted.</param>
    /// <remarks>
    /// The file is read, parsed, edited and written once for the whole batch, so a bulk action such as
    /// clearing every check does not rewrite the same file once per diagnostic. Every diagnostic keeps
    /// the same replacement, append and comment-preservation rules as <see cref="UpdateState"/>. An empty
    /// batch changes nothing and does not create a missing file.
    /// </remarks>
    /// <exception cref="T:System.ArgumentException">The path is missing, or a diagnostic code is missing.</exception>
    /// <exception cref="T:System.InvalidOperationException">The file does not exist, or it does not contain a non-built-in rule of the batch.</exception>
    void UpdateStates(string path, IReadOnlyCollection<DiagnosticRuleStateUpdate> updates);

    /// <summary>
    /// Removes every built-in override entry and every <c>isHidden</c> field from the user-readable files.
    /// </summary>
    void ResetBuiltInOverrides();

    /// <summary>
    /// Removes the built-in override entry of one diagnostic from the user-readable files.
    /// </summary>
    /// <param name="code">The stable diagnostic code.</param>
    /// <remarks>
    /// Every file is edited, because a second override for the same code would otherwise take over once
    /// the first one is gone. The managed practical-tour file is never edited.
    /// </remarks>
    /// <exception cref="T:System.ArgumentException">The code is missing.</exception>
    void ResetBuiltInOverride(string code);

    /// <summary>
    /// Removes one configured rule from the configuration file that declares it.
    /// </summary>
    /// <param name="path">The configuration file path reported by the diagnostic registration.</param>
    /// <param name="code">The stable diagnostic code.</param>
    /// <param name="ruleType">The rule type of the diagnostic.</param>
    /// <remarks>
    /// Comments and the other rules of the file are preserved. Removing the last rule writes an empty
    /// rule list, so the file remains a valid configuration that a later write can extend.
    /// </remarks>
    /// <exception cref="T:System.ArgumentException">The path or the code is missing, or the rule is built in.</exception>
    /// <exception cref="T:System.InvalidOperationException">The file does not exist.</exception>
    void DeleteRule(string path, string code, DiagnosticRuleType ruleType);
}
