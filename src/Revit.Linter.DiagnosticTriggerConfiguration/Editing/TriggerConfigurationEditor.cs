using System.Text;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Editing;

/// <summary>Applies minimal text edits to one trigger configuration document.</summary>
/// <remarks>
/// The editor patches only the span of the changed field, so comments, key order, quoting of untouched
/// values and the newline style survive an edit.
/// </remarks>
public sealed class TriggerConfigurationEditor
{
    private const string TriggersKey = "triggers";
    private const string NameKey = "name";
    private const string IsActiveKey = "isActive";

    private readonly YamlSequenceNode? _triggers;

    private TriggerConfigurationEditor(string text)
    {
        Text = text;
        NewLine = text.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";

        var stream = new YamlStream();
        stream.Load(new StringReader(text));
        if (stream.Documents.Count > 0 && stream.Documents[0].RootNode is YamlMappingNode root)
            _triggers = FindValue(root, TriggersKey) as YamlSequenceNode;
    }

    /// <summary>Gets the current document text.</summary>
    public string Text { get; }

    private string NewLine { get; }

    /// <summary>Parses trigger configuration text for editing.</summary>
    /// <param name="text">The complete configuration file content.</param>
    /// <returns>The editor over the unchanged text.</returns>
    /// <exception cref="YamlException">The text is not valid YAML.</exception>
    public static TriggerConfigurationEditor Parse(string text)
    {
        if (text is null) throw new ArgumentNullException(nameof(text));
        return new TriggerConfigurationEditor(text);
    }

    /// <summary>Determines whether the document contains a trigger with the name.</summary>
    /// <param name="name">The trigger name as written in the file.</param>
    public bool ContainsTrigger(string name) => FindTrigger(name) is not null;

    /// <summary>Sets the explicit active flag of one trigger.</summary>
    /// <param name="name">The trigger name as written in the file.</param>
    /// <param name="isActive">The new active flag.</param>
    /// <returns>The edited document text.</returns>
    /// <exception cref="InvalidOperationException">The trigger is not present in the document.</exception>
    public string SetTriggerActive(string name, bool isActive)
    {
        if (FindTrigger(name) is not { } trigger)
            throw new InvalidOperationException($"The trigger '{name}' is not present in the document.");

        string value = isActive ? "true" : "false";
        YamlNode? existing = FindValue(trigger, IsActiveKey);
        if (existing is not null)
        {
            return ApplyPatch(new TextPatch(
                existing.Start.Index,
                existing.End.Index - existing.Start.Index,
                value));
        }

        int indent = FieldIndent(trigger);
        YamlNode? last = trigger.Children.Count == 0 ? null : trigger.Children.Last().Value;
        long insertAt = LineBreakStart(last is null ? trigger.End.Index : NodeEndIndex(last));
        string insertion = NewLine + new string(' ', indent) + IsActiveKey + ": " + value;
        return ApplyPatch(new TextPatch(insertAt, 0, insertion));
    }

    /// <summary>Removes one trigger from the document while preserving the rest of the text.</summary>
    /// <param name="name">The trigger name as written in the file.</param>
    /// <returns>The edited document text.</returns>
    /// <exception cref="InvalidOperationException">The trigger is not present in the document.</exception>
    public string RemoveTrigger(string name)
    {
        if (FindTrigger(name) is not { } trigger)
            throw new InvalidOperationException($"The trigger '{name}' is not present in the document.");

        int start = LineStart((int)trigger.Start.Index);
        int end = (int)NodeEndIndex(trigger);
        if (end < Text.Length && Text[end] != '\r' && Text[end] != '\n'
            && (end == 0 || (Text[end - 1] != '\r' && Text[end - 1] != '\n')))
        {
            while (end < Text.Length && Text[end] != '\r' && Text[end] != '\n') end++;
        }

        if (end < Text.Length && Text[end] == '\r') end++;
        if (end < Text.Length && Text[end] == '\n') end++;
        return ApplyPatch(new TextPatch(start, Math.Max(0, end - start), string.Empty));
    }

    private int LineStart(int index)
    {
        int position = Math.Min(Math.Max(index, 0), Text.Length);
        int newline = position > 0 ? Text.LastIndexOf('\n', position - 1) : -1;
        return newline < 0 ? 0 : newline + 1;
    }

    private YamlMappingNode? FindTrigger(string name) =>
        _triggers?.Children
            .OfType<YamlMappingNode>()
            .FirstOrDefault(trigger =>
                string.Equals(Scalar(trigger, NameKey), name, StringComparison.Ordinal));

    private static int FieldIndent(YamlMappingNode trigger) =>
        FindKey(trigger, NameKey)?.Start.Column is long column
            ? (int)column - 1
            : (int)trigger.Start.Column - 1;

    private string ApplyPatch(TextPatch patch)
    {
        var result = new StringBuilder(Text);
        int start = (int)patch.Start;
        if (patch.Length == 0)
            result.Insert(start, patch.Replacement);
        else
            result.Remove(start, (int)patch.Length).Insert(start, patch.Replacement);
        return result.ToString();
    }

    private int LineBreakStart(long index)
    {
        int position;
        if (index <= 0) position = 0;
        else if (index >= Text.Length) position = Text.Length;
        else position = (int)index;
        int lineBreak = Text.IndexOf('\n', Math.Min(Text.Length, position));
        if (lineBreak < 0) return Text.Length;
        return lineBreak > 0 && Text[lineBreak - 1] == '\r' ? lineBreak - 1 : lineBreak;
    }

    private static YamlNode? FindKey(YamlMappingNode mapping, string key) =>
        mapping.Children
            .Where(pair => pair.Key is YamlScalarNode scalar
                           && string.Equals(scalar.Value, key, StringComparison.OrdinalIgnoreCase))
            .Select(pair => pair.Key)
            .FirstOrDefault();

    private static YamlNode? FindValue(YamlMappingNode mapping, string key)
    {
        KeyValuePair<YamlNode, YamlNode> pair = mapping.Children.FirstOrDefault(pair =>
            pair.Key is YamlScalarNode scalar
            && string.Equals(scalar.Value, key, StringComparison.OrdinalIgnoreCase));
        return pair.Key is null ? null : pair.Value;
    }

    private static string? Scalar(YamlMappingNode mapping, string key) =>
        FindValue(mapping, key) is YamlScalarNode scalar ? scalar.Value : null;

    private static long NodeEndIndex(YamlNode node)
    {
        long end = node.End.Index;
        switch (node)
        {
            case YamlSequenceNode sequence:
                foreach (YamlNode child in sequence.Children) end = Math.Max(end, NodeEndIndex(child));
                break;
            case YamlMappingNode mapping:
                foreach (KeyValuePair<YamlNode, YamlNode> pair in mapping.Children)
                    end = Math.Max(end, NodeEndIndex(pair.Value));
                break;
        }

        return end;
    }

    private readonly record struct TextPatch(long Start, long Length, string Replacement);
}
