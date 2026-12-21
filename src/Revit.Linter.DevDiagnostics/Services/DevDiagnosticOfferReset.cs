using Microsoft.Extensions.Logging;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

namespace Revit.Linter.DevDiagnostics.Services;

/// <summary>Forgets what the previous start recorded about the development checks.</summary>
/// <remarks>
/// A Debug start must show the offer of the development checks again, so reviewing the offer does not depend on
/// the answer given in the previous start. The reset removes the codes from the record of the offered and seen
/// checks and removes their built-in overrides from the configuration: an override makes the offer planner treat
/// the code as the user's own choice and skips it. DEV002 is the exception: it gets an explicit override, so it
/// stays known and shows only the preview mark, while DEV001 and DEV003 are new again. The preview mode is left
/// as the user set it, so the preview check is offered while the mode is off and only announced while it is on.
/// </remarks>
internal sealed class DevDiagnosticOfferReset(
    INewDiagnosticOffer offer,
    IDiagnosticCatalog catalog,
    IBuiltInDiagnosticStateProvider builtInStateProvider,
    IDiagnosticConfigurationWriter configurationWriter,
    ILogger<DevDiagnosticOfferReset> logger)
{
    private static readonly string[] Codes =
    [
        DevDiagnosticRegistrationProvider.NewCheckCode,
        DevDiagnosticRegistrationProvider.PreviewCheckCode,
        DevDiagnosticRegistrationProvider.NewPreviewCheckCode,
    ];

    /// <summary>Clears the offer state and the configuration entries of the development checks.</summary>
    internal void Reset()
    {
        foreach (string code in Codes)
            configurationWriter.ResetBuiltInOverride(code);
        // DEV002 stays known through an explicit override: the offer planner skips an overridden code, so the
        // row shows the preview mark alone while DEV001 and DEV003 keep their new marks.
        configurationWriter.UpdateState(
            builtInStateProvider.ConfigurationPath,
            DevDiagnosticRegistrationProvider.PreviewCheckCode,
            DiagnosticRuleType.BuiltIn,
            isActive: true,
            DiagnosticSeverity.Message,
            isHidden: false);
        // The catalog was built before the configuration lost the entries, so the states of the development
        // checks in memory are stale until it is rebuilt.
        catalog.Refresh();
        offer.Forget(Codes);
        logger.LogInformation("Reset the offer state of the development checks");
    }
}
