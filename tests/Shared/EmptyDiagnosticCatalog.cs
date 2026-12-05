using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.Testing;

/// <summary>Publishes an empty diagnostic catalog and no change events.</summary>
internal sealed class EmptyCatalog : IDiagnosticCatalog
{
#pragma warning disable CS0067 // The tests only read the snapshot; nobody subscribes.
    public event EventHandler<DiagnosticCatalogChangedEventArgs>? Changed;
    public event EventHandler<DiagnosticCatalogRefreshFailedEventArgs>? RefreshFailed;
#pragma warning restore CS0067

    public IDiagnosticCatalogSnapshotLease AcquireSnapshot() => new EmptyLease();

    public void Refresh()
    {
    }

    private sealed class EmptyLease : IDiagnosticCatalogSnapshotLease
    {
        public long Version => 0;

        public DiagnosticCatalogSnapshot Snapshot { get; } = new([], []);

        public void Dispose()
        {
        }
    }
}
