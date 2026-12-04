using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.Presentation.Models;

/// <summary>Remembers how the product handles an exported report.</summary>
/// <remarks>
/// The setting belongs to the user, not to a document: it is kept next to the other settings and applies to
/// every export, from the report pane and from the batch check.
/// </remarks>
[StoreFile("reportExport.yml")]
public sealed class ReportExportSettings
{
    /// <summary>Gets or sets whether the saved report opens at once in its associated application.</summary>
    public bool OpenAfterExport { get; set; } = true;
}
