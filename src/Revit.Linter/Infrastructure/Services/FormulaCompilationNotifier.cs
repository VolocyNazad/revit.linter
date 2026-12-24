using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;

namespace Revit.Linter.Infrastructure.Services;

internal sealed class FormulaCompilationNotifier(
    IAlertService alertService,
    IStringLocalizer<GlobalLocalizations> localizer,
    ILogger<FormulaCompilationNotifier> logger) : IFormulaCompilationNotifier
{
    private const string AlertId = "formula-compilation-failed";
    private int _notificationRequested;

    public void Notify()
    {
        if (Interlocked.Exchange(ref _notificationRequested, 1) != 0)
            return;

        try
        {
            alertService.Show(new AlertRequest(
                AlertId,
                AlertPlacement.Diagnostics,
                AlertSeverity.Warning,
                localizer["formulaCompilation_failed_title"],
                localizer["formulaCompilation_failed_message"]));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to show a formula compilation error");
        }
    }
}
