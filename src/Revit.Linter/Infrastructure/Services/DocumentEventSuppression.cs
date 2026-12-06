using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.Infrastructure.Services;

/// <summary>Counts the open scopes that suppress the document events of internal documents.</summary>
/// <remarks>
/// The host raises the events only while no scope is open, so the panes, the document selector and a guided
/// session never see the documents a batch check opens for itself. A scope is safe to dispose twice.
/// </remarks>
internal sealed class DocumentEventSuppression : IDocumentEventSuppression
{
    private int _depth;

    /// <inheritdoc />
    public bool IsActive => Volatile.Read(ref _depth) > 0;

    /// <inheritdoc />
    public IDisposable Suppress()
    {
        Interlocked.Increment(ref _depth);
        return new Scope(this);
    }

    private void Release()
    {
        if (Interlocked.Decrement(ref _depth) < 0)
        {
            // A stray extra release must not suppress the events for the rest of the session.
            Interlocked.Exchange(ref _depth, 0);
        }
    }

    private sealed class Scope(DocumentEventSuppression owner) : IDisposable
    {
        private DocumentEventSuppression? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Release();
    }
}
