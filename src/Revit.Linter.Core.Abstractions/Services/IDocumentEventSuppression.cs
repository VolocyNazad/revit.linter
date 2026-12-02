namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>Marks the document events of documents that a feature opens only for its own work.</summary>
/// <remarks>
/// A batch check opens many saved documents in the running session. They are internal to the batch, so the
/// panes must not treat them as documents the user opened or closed, and a guided session must not advance
/// on them. The suppression is a counter: nested scopes keep the events suppressed until the last one ends.
/// </remarks>
public interface IDocumentEventSuppression
{
    /// <summary>Gets whether document events are suppressed now.</summary>
    bool IsActive { get; }

    /// <summary>Suppresses document events until the returned scope is disposed.</summary>
    /// <returns>The scope that ends the suppression.</returns>
    IDisposable Suppress();
}
