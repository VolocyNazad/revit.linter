namespace Revit.Linter.DiagnosticTriggers.Abstractions.Models;

/// <summary>Describes one request to confirm triggered diagnostic runs for a document.</summary>
public sealed class TriggerPromptRequest
{
    private readonly Lock _sync = new();
    private readonly List<string> _triggerNames = [];

    /// <summary>Initializes a request for the document and its triggered runs.</summary>
    /// <param name="documentTitle">The title of the document the trigger fired for.</param>
    /// <param name="triggerNames">The names of the triggers waiting for confirmation.</param>
    /// <param name="allowLater">Whether the prompt offers the <see cref="TriggerPromptChoice.Later"/> choice.</param>
    public TriggerPromptRequest(
        string documentTitle,
        IEnumerable<string> triggerNames,
        bool allowLater = true)
    {
        DocumentTitle = documentTitle;
        AllowLater = allowLater;
        foreach (string triggerName in triggerNames)
            AddTrigger(triggerName);
    }

    /// <summary>Gets the title of the document the triggers fired for.</summary>
    public string DocumentTitle { get; }

    /// <summary>Gets whether the prompt offers the <see cref="TriggerPromptChoice.Later"/> choice.</summary>
    public bool AllowLater { get; }

    /// <summary>Gets the names of the triggers waiting for confirmation in display order.</summary>
    /// <returns>A snapshot of the trigger names.</returns>
    public IReadOnlyList<string> GetTriggerNames()
    {
        lock (_sync) return [.. _triggerNames];
    }

    /// <summary>Occurs after another trigger joined the pending confirmation request.</summary>
    public event EventHandler? Changed;

    /// <summary>Adds a trigger to the request unless it is already listed.</summary>
    /// <param name="triggerName">The trigger name.</param>
    /// <returns><see langword="true"/> when the trigger was added; otherwise, <see langword="false"/>.</returns>
    internal bool AddTrigger(string triggerName)
    {
        lock (_sync)
        {
            if (_triggerNames.Contains(triggerName, StringComparer.Ordinal)) return false;
            _triggerNames.Add(triggerName);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }
}
