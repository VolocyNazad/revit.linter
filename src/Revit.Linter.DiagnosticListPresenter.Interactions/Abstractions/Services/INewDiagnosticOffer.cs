namespace Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

/// <summary>Offers the built-in diagnostics that appeared after the user's last start.</summary>
/// <remarks>
/// A new diagnostic is disabled for an existing user until the user enables it, so an update never changes
/// what the product checks without a decision. The first start of the product records the diagnostics of that
/// start and offers nothing.
/// </remarks>
public interface INewDiagnosticOffer
{
    /// <summary>Raised after the set of offered diagnostics changes.</summary>
    event EventHandler? Changed;

    /// <summary>Gets the diagnostics offered now and not yet answered; empty after the user answers.</summary>
    IReadOnlyCollection<string> PendingCodes { get; }

    /// <summary>Gets the diagnostics whose rows show the new mark now.</summary>
    /// <remarks>
    /// The set also holds the preview codes that appeared new, so a running preview check carries the mark
    /// next to its preview icon.
    /// </remarks>
    IReadOnlyCollection<string> NewCodes { get; }

    /// <summary>Records that the user answered for some offered diagnostics.</summary>
    /// <param name="codes">The codes the user enabled or disabled in the list.</param>
    /// <remarks>
    /// A code the user changed in the list stops being offered: its badge disappears and the alert shows the
    /// remaining count. The code keeps the state the user chose.
    /// </remarks>
    void Acknowledge(IReadOnlyCollection<string> codes);

    /// <summary>Removes the codes from the record of the diagnostics that were offered and seen.</summary>
    /// <param name="codes">The codes to forget.</param>
    /// <remarks>
    /// The next start treats a forgotten code as new and offers it again. The configuration entry of the check
    /// keeps its state.
    /// </remarks>
    void Forget(IReadOnlyCollection<string> codes);

    /// <summary>Finds the new diagnostics, disables them and shows the offer.</summary>
    void OfferNewDiagnostics();
}
