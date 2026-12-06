using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.DiagnosticConfiguration.Editing;
using Revit.Linter.DiagnosticConfiguration.Infrastructure;
using Revit.Linter.DiagnosticConfiguration.Models;

namespace Revit.Linter.ConfigurationPath.Services;

/// <summary>
/// Writes diagnostic state changes into the YAML configuration without reformatting the rest of the file.
/// </summary>
/// <remarks>
/// The writer delegates the text edit to <see cref="DiagnosticConfigurationEditor"/>, which patches only the
/// scalar spans of the fields it changes. Comments, key order, quoting of untouched values and the byte order
/// mark survive, which matters because the configuration files are documented by hand. When a built-in
/// override does not exist yet, the writer appends it at the end of the rule list under the
/// <c># Built-in overrides</c> marker.
/// </remarks>
public sealed class DiagnosticConfigurationWriter : IDiagnosticConfigurationWriter
{
    private const string BuiltInOverridesMarker = "# Built-in overrides";
    private static readonly TimeSpan _watcherSuppression = TimeSpan.FromSeconds(3);
    private readonly DiagnosticConfigurationService _configurationService;

    /// <summary>Creates the writer over the shared configuration service.</summary>
    /// <param name="configurationService">The configuration service whose file set and change watcher are used.</param>
    public DiagnosticConfigurationWriter(DiagnosticConfigurationService configurationService)
        => _configurationService = configurationService;

    /// <inheritdoc />
    public void UpdateState(
        string path,
        string code,
        DiagnosticRuleType ruleType,
        bool isActive,
        DiagnosticSeverity severity,
        bool isHidden) =>
        UpdateStates(
            path,
            [new DiagnosticRuleStateUpdate(code, ruleType, isActive, severity, isHidden)]);

    /// <inheritdoc />
    public void UpdateStates(string path, IReadOnlyCollection<DiagnosticRuleStateUpdate> updates)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("The path is required.", nameof(path));
        if (updates is null) throw new ArgumentNullException(nameof(updates));
        if (updates.Count == 0) return;
        if (updates.Any(update => string.IsNullOrWhiteSpace(update.Code)))
            throw new ArgumentException("The code is required.", nameof(updates));

        _configurationService.SuppressWatcherChanges(_watcherSuppression);
        try
        {
            if (!File.Exists(path))
            {
                if (updates.Any(update => update.RuleType != DiagnosticRuleType.BuiltIn))
                    throw new InvalidOperationException($"The configuration file '{path}' does not exist.");
                ConfigurationPathUtils.EnsureConfigurationFile(path);
            }

            string text = File.ReadAllText(path);
            DiagnosticConfigurationEditor editor = DiagnosticConfigurationEditor.Parse(text);
            List<DiagnosticRuleScalarUpdate> existing = [];
            List<DiagnosticRuleStateUpdate> appended = [];
            foreach (DiagnosticRuleStateUpdate update in updates)
            {
                var location = new DiagnosticRuleLocation(update.RuleType, update.Code);
                if (editor.ContainsRule(location))
                {
                    existing.Add(new DiagnosticRuleScalarUpdate(location, BuildStateFields(update)));
                }
                else if (update.RuleType == DiagnosticRuleType.BuiltIn)
                {
                    appended.Add(update);
                }
                else
                {
                    throw new InvalidOperationException(
                        $"The configuration file '{path}' does not contain the rule '{update.Code}'.");
                }
            }

            // One text edit pass for every existing rule, so a bulk action rewrites the file once. The
            // appended overrides form one block, which keeps their order and writes the marker once.
            string updated = existing.Count > 0 ? editor.SetScalars(existing) : text;
            if (appended.Count > 0)
            {
                updated = DiagnosticConfigurationEditor.Parse(updated).AppendRule(
                    string.Join(Environment.NewLine, appended.Select(BuildBuiltInEntry)),
                    BuiltInOverridesMarker);
            }

            if (string.Equals(updated, text, StringComparison.Ordinal)) return;

            // A span edit that would produce invalid YAML must never replace the user's file: the next
            // state write could not parse it, so every later check toggle would fail to persist. The
            // validation reuses the same parse path as the edit itself.
            DiagnosticConfigurationEditor.Parse(updated);

            DiagnosticConfigurationFileWriter.WriteAtomically(path, updated);
            _configurationService.Invalidate();
        }
        finally
        {
            _configurationService.SuppressWatcherChanges(_watcherSuppression);
        }
    }

    private static List<KeyValuePair<string, string>> BuildStateFields(DiagnosticRuleStateUpdate update) =>
    [
        new("isActive", update.IsActive ? "true" : "false"),
        new("severity", $"\"{update.Severity}\""),
        new("isHidden", update.IsHidden ? "true" : "false"),
    ];

    /// <inheritdoc />
    public void ResetBuiltInOverrides() => EditUserFiles(editor =>
    {
        foreach (DiagnosticRuleLocation rule in editor.GetRules())
        {
            editor = DiagnosticConfigurationEditor.Parse(
                rule.Type == DiagnosticRuleType.BuiltIn
                    ? editor.RemoveRule(rule)
                    : editor.RemoveField(rule, "isHidden"));
        }

        return editor;
    });

    /// <inheritdoc />
    public void ResetBuiltInOverride(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("The code is required.", nameof(code));

        EditUserFiles(editor =>
        {
            foreach (DiagnosticRuleLocation rule in editor.GetRules())
            {
                if (rule.Type != DiagnosticRuleType.BuiltIn
                    || !string.Equals(rule.Code, code, StringComparison.Ordinal))
                    continue;
                editor = DiagnosticConfigurationEditor.Parse(editor.RemoveRule(rule));
            }

            return editor;
        });
    }

    /// <inheritdoc />
    public void DeleteRule(string path, string code, DiagnosticRuleType ruleType)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("The path is required.", nameof(path));
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("The code is required.", nameof(code));
        if (ruleType == DiagnosticRuleType.BuiltIn)
            throw new ArgumentException(
                "A built-in diagnostic is reset to its defaults instead of being deleted.", nameof(ruleType));

        _configurationService.SuppressWatcherChanges(_watcherSuppression);
        try
        {
            if (!File.Exists(path))
                throw new InvalidOperationException($"The configuration file '{path}' does not exist.");

            string text = File.ReadAllText(path);
            string updated = DiagnosticConfigurationEditor
                .Parse(text)
                .RemoveRule(new DiagnosticRuleLocation(ruleType, code));
            if (string.Equals(updated, text, StringComparison.Ordinal)) return;

            // A span edit that would produce invalid YAML must never replace the user's file, as in UpdateStates.
            DiagnosticConfigurationEditor.Parse(updated);
            DiagnosticConfigurationFileWriter.WriteAtomically(path, updated);
            _configurationService.Invalidate();
        }
        finally
        {
            _configurationService.SuppressWatcherChanges(_watcherSuppression);
        }
    }

    private void EditUserFiles(Func<DiagnosticConfigurationEditor, DiagnosticConfigurationEditor> edit)
    {
        _configurationService.SuppressWatcherChanges(_watcherSuppression);
        try
        {
            foreach (DiagnosticConfigurationFileDescriptor file in _configurationService.Files)
            {
                if (file.IsTour || !File.Exists(file.Path)) continue;

                string text = File.ReadAllText(file.Path);
                DiagnosticConfigurationEditor updated = edit(DiagnosticConfigurationEditor.Parse(text));
                if (string.Equals(updated.Text, text, StringComparison.Ordinal)) continue;

                DiagnosticConfigurationFileWriter.WriteAtomically(file.Path, updated.Text);
            }

            _configurationService.Invalidate();
        }
        finally
        {
            _configurationService.SuppressWatcherChanges(_watcherSuppression);
        }
    }

    private static string BuildBuiltInEntry(DiagnosticRuleStateUpdate update) =>
        "- type: builtIn" + Environment.NewLine +
        $"  code: \"{update.Code}\"" + Environment.NewLine +
        $"  isActive: {(update.IsActive ? "true" : "false")}" + Environment.NewLine +
        $"  severity: \"{update.Severity}\"" + Environment.NewLine +
        $"  isHidden: {(update.IsHidden ? "true" : "false")}";
}
