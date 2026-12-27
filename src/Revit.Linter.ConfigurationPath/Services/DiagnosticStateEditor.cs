using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.ConfigurationPath.Services;

/// <inheritdoc />
public sealed class DiagnosticStateEditor(IDiagnosticConfigurationWriter writer) : IDiagnosticStateEditor
{
    /// <inheritdoc />
    public void SetState(
        IDiagnosticIdentity identity,
        DiagnosticState state,
        DiagnosticRuleType? ruleType,
        string configurationPath,
        bool isActive,
        DiagnosticSeverity severity)
    {
        if (identity is null) throw new ArgumentNullException(nameof(identity));
        if (state is null) throw new ArgumentNullException(nameof(state));
        if (string.IsNullOrWhiteSpace(configurationPath))
            throw new ArgumentException("The configuration path is required.", nameof(configurationPath));

        writer.UpdateState(
            configurationPath,
            identity.Code,
            ruleType ?? DiagnosticRuleType.BuiltIn,
            isActive,
            severity,
            state.IsHidden);
        state.IsActive = isActive;
        state.Severity = severity;
    }

    /// <inheritdoc />
    public void ResetToDefaults(IDiagnosticIdentity identity, DiagnosticState state)
    {
        if (identity is null) throw new ArgumentNullException(nameof(identity));
        if (state is null) throw new ArgumentNullException(nameof(state));

        writer.ResetBuiltInOverride(identity.Code);
        state.IsActive = identity.IsActive;
        state.Severity = identity.DefaultSeverity;
        state.IsHidden = false;
    }
}
