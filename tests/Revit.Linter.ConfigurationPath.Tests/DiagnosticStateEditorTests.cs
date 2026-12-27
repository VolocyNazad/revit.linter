using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.ConfigurationPath.Services;
using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.ConfigurationPath.Tests;

/// <summary>
/// Covers persisting check settings from the report finding menu and keeping the shared runtime state
/// consistent with the configuration file.
/// </summary>
public sealed class DiagnosticStateEditorTests
{
    [Fact]
    public void SetState_writes_the_rule_and_updates_the_shared_state()
    {
        FakeConfigurationWriter writer = new();
        DiagnosticStateEditor editor = new(writer);
        ElementDiagnosticId identity = CreateIdentity();
        DiagnosticState state = new(isActive: true, DiagnosticSeverity.Message, isHidden: true);

        editor.SetState(
            identity,
            state,
            DiagnosticRuleType.Custom,
            "diagnostics.config.yaml",
            isActive: false,
            DiagnosticSeverity.Warning);

        Assert.Equal("diagnostics.config.yaml", writer.Path);
        Assert.Equal("SHRD001", writer.Code);
        Assert.Equal(DiagnosticRuleType.Custom, writer.RuleType);
        Assert.False(writer.IsActive);
        Assert.Equal(DiagnosticSeverity.Warning, writer.Severity);
        Assert.True(writer.IsHidden);
        Assert.False(state.IsActive);
        Assert.Equal(DiagnosticSeverity.Warning, state.Severity);
        Assert.True(state.IsHidden);
    }

    [Fact]
    public void SetState_uses_the_built_in_rule_type_when_the_registration_has_none()
    {
        FakeConfigurationWriter writer = new();
        DiagnosticStateEditor editor = new(writer);
        DiagnosticState state = new(isActive: true, DiagnosticSeverity.Message, isHidden: false);

        editor.SetState(
            CreateIdentity(),
            state,
            ruleType: null,
            "diagnostics.config.yaml",
            isActive: true,
            DiagnosticSeverity.Error);

        Assert.Equal(DiagnosticRuleType.BuiltIn, writer.RuleType);
        Assert.Equal(DiagnosticSeverity.Error, state.Severity);
    }

    [Fact]
    public void SetState_keeps_the_state_unchanged_when_the_write_fails()
    {
        FakeConfigurationWriter writer = new() { Failure = new IOException("disk full") };
        DiagnosticStateEditor editor = new(writer);
        DiagnosticState state = new(isActive: true, DiagnosticSeverity.Message, isHidden: false);

        Assert.Throws<IOException>(() => editor.SetState(
            CreateIdentity(),
            state,
            DiagnosticRuleType.Custom,
            "diagnostics.config.yaml",
            isActive: false,
            DiagnosticSeverity.Error));

        Assert.True(state.IsActive);
        Assert.Equal(DiagnosticSeverity.Message, state.Severity);
    }

    [Fact]
    public void ResetToDefaults_removes_the_override_and_restores_the_declared_defaults()
    {
        FakeConfigurationWriter writer = new();
        DiagnosticStateEditor editor = new(writer);
        DiagnosticState state = new(isActive: false, DiagnosticSeverity.Warning, isHidden: true);

        editor.ResetToDefaults(CreateIdentity(), state);

        Assert.Equal("SHRD001", writer.ResetCode);
        Assert.True(state.IsActive);
        Assert.Equal(DiagnosticSeverity.Error, state.Severity);
        Assert.False(state.IsHidden);
    }

    [Fact]
    public void ResetToDefaults_keeps_the_state_unchanged_when_the_remove_fails()
    {
        FakeConfigurationWriter writer = new() { Failure = new IOException("disk full") };
        DiagnosticStateEditor editor = new(writer);
        DiagnosticState state = new(isActive: false, DiagnosticSeverity.Warning, isHidden: true);

        Assert.Throws<IOException>(() => editor.ResetToDefaults(CreateIdentity(), state));

        Assert.False(state.IsActive);
        Assert.Equal(DiagnosticSeverity.Warning, state.Severity);
        Assert.True(state.IsHidden);
    }

    private static ElementDiagnosticId CreateIdentity() =>
        new("SHRD001", "Description", "Message", DiagnosticSeverity.Error, isActive: true, isObsolete: false, string.Empty);

    private sealed class FakeConfigurationWriter : IDiagnosticConfigurationWriter
    {
        public Exception? Failure { get; init; }
        public string? Path { get; private set; }
        public string? Code { get; private set; }
        public DiagnosticRuleType? RuleType { get; private set; }
        public bool IsActive { get; private set; }
        public DiagnosticSeverity Severity { get; private set; }
        public bool IsHidden { get; private set; }
        public string? ResetCode { get; private set; }

        public void UpdateState(
            string path,
            string code,
            DiagnosticRuleType ruleType,
            bool isActive,
            DiagnosticSeverity severity,
            bool isHidden)
        {
            if (Failure is not null) throw Failure;
            Path = path;
            Code = code;
            RuleType = ruleType;
            IsActive = isActive;
            Severity = severity;
            IsHidden = isHidden;
        }

        public void UpdateStates(string path, IReadOnlyCollection<DiagnosticRuleStateUpdate> updates) =>
            throw new NotSupportedException();

        public void ResetBuiltInOverrides() => throw new NotSupportedException();

        public void ResetBuiltInOverride(string code)
        {
            if (Failure is not null) throw Failure;
            ResetCode = code;
        }

        public void DeleteRule(string path, string code, DiagnosticRuleType ruleType) =>
            throw new NotSupportedException();
    }
}
