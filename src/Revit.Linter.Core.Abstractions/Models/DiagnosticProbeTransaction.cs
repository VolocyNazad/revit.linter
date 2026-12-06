namespace Revit.Linter.Core.Abstractions.Models;

/// <summary>
/// Names the model change a diagnostic opens to probe the document and revert it at once.
/// </summary>
/// <remarks>
/// A probe commits a transaction only to make Revit validate the change and report a failure; the
/// whole change is reverted with a transaction group rollback, so the document keeps its state. The
/// change monitor ignores a transaction with this name: a probe is not a model change, and treating
/// it as one would refresh findings and start the run again.
/// </remarks>
public static class DiagnosticProbeTransaction
{
    /// <summary>Gets the name of the transaction a diagnostic probe opens.</summary>
    public const string Name = "Revit Linter: diagnostic probe";
}
