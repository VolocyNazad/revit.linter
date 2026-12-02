using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;

namespace Revit.Linter.Diagnostic.Abstractions.Models;

/// <summary>Holds the findings of a diagnostic run that was not published to the report panes.</summary>
/// <param name="Result">The outcome of the run.</param>
/// <param name="Reports">The findings the run produced, including the failure reports of failed checks.</param>
/// <remarks>
/// A collector is used when the caller owns the findings, for example a batch check of saved documents:
/// the report panes keep the findings of the active document and stay untouched. The report objects carry
/// the document they were produced from, so the caller reads them before the document is closed.
/// </remarks>
public sealed record DiagnosticCollection(
    DiagnosticServiceResult Result,
    IReadOnlyList<DiagnosticReport> Reports);
