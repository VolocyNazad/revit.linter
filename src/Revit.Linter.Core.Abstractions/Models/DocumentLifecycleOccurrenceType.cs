namespace Revit.Linter.Core.Abstractions.Models;

/// <summary>The kind of document lifecycle event published by the host.</summary>
public enum DocumentLifecycleOccurrenceType
{
    /// <summary>A document was opened or created.</summary>
    Opened,

    /// <summary>A document was saved or saved under another name.</summary>
    Saved,

    /// <summary>A document finished synchronizing with its central model.</summary>
    Synchronized,

    /// <summary>A document is about to be closed.</summary>
    Closing,
}
