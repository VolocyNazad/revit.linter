using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>Publishes the document lifecycle events observed by the add-in host.</summary>
/// <remarks>
/// The host owns the single Revit subscription and raises these events on the Revit thread. Modules
/// that react to saves, synchronization, opening or closing observe this contract instead of
/// subscribing to Revit application events themselves. The event carries the document title and the
/// occurrence time, not the Revit document object; a consumer resolves the document through its own host
/// seam while the document is still open.
/// </remarks>
public interface IDocumentLifecycleOccurrenceSource
{
    /// <summary>Occurs when Revit raises one of the observed document lifecycle events.</summary>
    event Action<DocumentLifecycleOccurrence>? Occurred;
}
