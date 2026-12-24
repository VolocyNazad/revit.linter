namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Holds the check codes selected for one triggered run.</summary>
/// <param name="IncludedCodes">The codes to run, or <see langword="null"/> to run every enabled check.</param>
/// <param name="Warnings">Problems found while resolving the configured check list.</param>
internal sealed record DiagnosticCheckSelection(
    IReadOnlyCollection<string>? IncludedCodes,
    IReadOnlyList<string> Warnings);
