using Autodesk.Revit.DB;
using Revit.Linter.ElementIgnoring.Abstractions.Models;

namespace Revit.Linter.ElementIgnoring.Abstractions.Services;

/// <summary>
/// Lists and removes the ignored elements of one document.
/// </summary>
/// <remarks>
/// The list holds element-level entries addressing one element and document-level entries
/// suppressing every finding of a diagnostic. All members require a valid Revit API context.
/// The mutating members must be called inside an open transaction owned by the caller.
/// </remarks>
public interface IIgnoreListManager
{
    /// <summary>
    /// Raised after entries are removed from the stored ignore list of a document.
    /// </summary>
    /// <remarks>
    /// The event fires inside the transaction that writes the list, before the caller commits it. A
    /// consumer that shows findings must not read the stored state synchronously: it has to defer its work
    /// to a later Revit API context, such as the next Idling event, where the transaction has finished or
    /// been rolled back.
    /// </remarks>
    event EventHandler<IgnoreListEntriesRemovedEventArgs>? EntriesRemoved;

    /// <summary>
    /// Gets every ignore entry stored in the document, including entries whose elements no longer exist.
    /// </summary>
    /// <param name="document">The document whose ignore list is read.</param>
    /// <returns>The stored entries in no particular order.</returns>
    IReadOnlyList<IgnoreListEntry> GetEntries(Document document);

    /// <summary>
    /// Determines whether the document has any ignore entry, element-level or document-level.
    /// </summary>
    /// <param name="document">The document whose ignore list is checked.</param>
    /// <returns><see langword="true"/> when at least one entry exists; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// Unlike <see cref="GetEntries"/>, this does not resolve the entries into elements and allocates
    /// neither list, so it is suitable for checking whether an ignored-only pass has work to do.
    /// </remarks>
    bool HasEntries(Document document);

    /// <summary>
    /// Removes the ignore entry of an element for the specified diagnostic.
    /// </summary>
    /// <param name="code">The diagnostic code.</param>
    /// <param name="element">The element to stop ignoring.</param>
    /// <returns><see langword="true"/> when an entry was removed; otherwise, <see langword="false"/>.</returns>
    bool Remove(string code, Element element);

    /// <summary>
    /// Removes the document-level ignore entry for the specified diagnostic.
    /// </summary>
    /// <param name="code">The diagnostic code.</param>
    /// <param name="document">The document to stop ignoring.</param>
    /// <returns><see langword="true"/> when an entry was removed; otherwise, <see langword="false"/>.</returns>
    bool RemoveDocument(string code, Document document);

    /// <summary>
    /// Removes the entries whose elements no longer exist in the document.
    /// </summary>
    /// <param name="document">The document whose ignore list is cleaned.</param>
    /// <returns>The number of removed entries.</returns>
    /// <remarks>
    /// Missing entries are also dropped on every write and on settled pane loads, so this stays
    /// for explicit maintenance only. Detector runs never purge: an element restored by undo keeps
    /// its identifier.
    /// </remarks>
    int RemoveMissing(Document document);

    /// <summary>
    /// Removes the entries of the document, optionally limited to one diagnostic code.
    /// </summary>
    /// <param name="document">The document whose ignore list is cleared.</param>
    /// <param name="code">The diagnostic code to clear, or <see langword="null"/> for every code.</param>
    /// <returns>The number of removed entries.</returns>
    /// <remarks>
    /// Clears element-level and document-level entries alike.
    /// </remarks>
    int Clear(Document document, string? code = null);
}
