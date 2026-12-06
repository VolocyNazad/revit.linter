using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.DiagnosticListPresenter.Models;

/// <summary>Remembers which built-in diagnostics the user has seen and which are still offered.</summary>
/// <remarks>
/// The file is per user and not per Revit version: the same diagnostic code keeps its meaning across the
/// versions the add-in supports, and a code that is absent from one version must not be offered again in the
/// next one. The configuration files themselves stay per Revit version.
/// </remarks>
[StoreFile("newDiagnostics.yml")]
public sealed class NewDiagnosticSettings
{
    /// <summary>Gets or sets whether the product has recorded the diagnostics of a previous start.</summary>
    /// <remarks>A file without this flag is treated as a first run, so an upgrade from a build without the offer
    /// enables nothing and disables nothing.</remarks>
    public bool Initialized { get; set; }

    /// <summary>Gets or sets every built-in code the user has seen.</summary>
    public List<string> KnownCodes { get; set; } = [];

    /// <summary>Gets or sets the codes offered now and not yet answered.</summary>
    public List<string> PendingCodes { get; set; } = [];

    /// <summary>Gets or sets the preview codes offered to enable the preview mode and not yet answered.</summary>
    public List<string> PendingPreviewCodes { get; set; } = [];

    /// <summary>Gets or sets the codes that appeared as preview and are still preview.</summary>
    /// <remarks>The set lets a later start offer a check that leaves preview while it is off.</remarks>
    public List<string> PreviewIntroducedCodes { get; set; } = [];

    /// <summary>Removes the codes from every list that records a seen or offered check.</summary>
    /// <param name="codes">The codes to forget.</param>
    public void Forget(IReadOnlyCollection<string> codes)
    {
        HashSet<string> forgotten = new(codes ?? [], StringComparer.Ordinal);
        KnownCodes.RemoveAll(forgotten.Contains);
        PendingCodes.RemoveAll(forgotten.Contains);
        PendingPreviewCodes.RemoveAll(forgotten.Contains);
        PreviewIntroducedCodes.RemoveAll(forgotten.Contains);
    }
}
