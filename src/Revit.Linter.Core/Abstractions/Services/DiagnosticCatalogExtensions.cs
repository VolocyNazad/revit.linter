using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.Core.Abstractions.Services;

/// <summary>Reads catalog state that the preview-feature panes share.</summary>
public static class DiagnosticCatalogExtensions
{
    /// <summary>Returns whether the catalog holds an enabled diagnostic marked as preview.</summary>
    /// <param name="catalog">The catalog to inspect.</param>
    public static bool HasEnabledPreviewChecks(this IDiagnosticCatalog catalog)
    {
        using IDiagnosticCatalogSnapshotLease lease = catalog.AcquireSnapshot();
        DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
        return snapshot.ElementDiagnostics.Any(registration =>
                   registration.Identity.IsPreview && registration.State.IsEnabled)
               || snapshot.DocumentDiagnostics.Any(registration =>
                   registration.Identity.IsPreview && registration.State.IsEnabled);
    }
}
