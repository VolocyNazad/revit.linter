using Autodesk.Revit.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.Infrastructure.ExternalCommands;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter;

/// <summary>Opens the settings window of the features that are still in preview.</summary>
/// <remarks>The command does not require an active document or a Revit transaction.</remarks>
[Transaction(TransactionMode.Manual)]
public sealed class ShowPreviewFeaturesCommand : ExternalCommand
{
    /// <inheritdoc />
    public override void Execute()
    {
        IServiceProvider provider = Program.Provider;
        try
        {
            provider.GetRequiredService<IPreviewFeatures>().ShowSettings();
        }
        catch (Exception exception)
        {
            provider.GetRequiredService<ILogger<ShowPreviewFeaturesCommand>>()
                .LogError(exception, "Failed to open the preview features");
            var localizer = provider.GetRequiredService<IStringLocalizer<GlobalLocalizations>>();
            _ = provider.GetRequiredService<IDialog>().Show(new DialogRequest(
                localizer["previewFeatures_showFailed_message", exception.Message]));
        }
    }
}
