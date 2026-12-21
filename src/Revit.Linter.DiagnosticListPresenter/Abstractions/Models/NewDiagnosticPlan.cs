namespace Revit.Linter.DiagnosticListPresenter.Abstractions.Models;

/// <summary>Describes which diagnostics a user has seen and which of them are still new.</summary>
/// <param name="NewCodes">The diagnostics that appeared after the user's last start and need an offer.</param>
/// <param name="KnownCodes">The complete set to remember as seen.</param>
/// <param name="IsFirstRun">Whether the product had no record of the user's diagnostics yet.</param>
public sealed record NewDiagnosticPlan(
    IReadOnlyList<string> NewCodes,
    IReadOnlyList<string> KnownCodes,
    bool IsFirstRun);