using Autodesk.Revit.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Infrastructure.ExternalCommands;
using Revit.Linter.Infrastructure.Utils;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;

namespace Revit.Linter;

/// <summary>Toggles all Revit Linter dockable panes as a group.</summary>
[Transaction(TransactionMode.Manual)]
public class ShowAllPanesCommand : ExternalCommand
{
    /// <inheritdoc />
    public override void Execute()
    {
        List<DockablePane> panes =
        [
            Application.GetDockablePane(DiagnosticReportPaneUtils.PaneId),
            Application.GetDockablePane(FixReportPaneUtils.PaneId),
            Application.GetDockablePane(DiagnosticListPaneUtils.PaneId),
            Application.GetDockablePane(IgnoreListPaneUtils.PaneId),
        ];
        ILogger<ShowAllPanesCommand>? logger = Program.TryGetService<ILogger<ShowAllPanesCommand>>();
        if (Program.Provider.GetRequiredService<IPreviewFeaturesMode>().IsEnabled)
        {
            if (DockablePane.PaneExists(TriggerListPaneUtils.PaneId))
                panes.Add(Application.GetDockablePane(TriggerListPaneUtils.PaneId));
            else
                logger?.LogWarning("The diagnostic-triggers pane is not registered");
        }
        else
        {
            logger?.LogInformation("The diagnostic-triggers pane is hidden because the experimental-feature mode is off");
        }

        DockablePane fixPane = Application.GetDockablePane(FixReportPaneUtils.PaneId);
        DockablePane ignorePane = Application.GetDockablePane(IgnoreListPaneUtils.PaneId);
        bool fixPaneWasShown = fixPane.IsShown();
        bool ignorePaneWasShown = ignorePane.IsShown();
        bool hidePanes = panes.All(pane => pane.IsShown());
        logger?.LogInformation(
            "Toggling {PaneCount} diagnostic panes; hide={HidePanes}; shown before: {ShownStates}",
            panes.Count,
            hidePanes,
            string.Join(",", panes.Select(pane => pane.IsShown())));
        foreach (DockablePane pane in panes)
        {
            if (hidePanes) pane.Hide();
            else if (!pane.IsShown()) pane.Show();
        }

        if (!fixPaneWasShown && fixPane.IsShown())
            Program.Provider.GetRequiredService<IUserInterfaceActivityStream>()
                .Publish(new FixListPaneShownActivity());
        if (!ignorePaneWasShown && ignorePane.IsShown())
            Program.Provider.GetRequiredService<IUserInterfaceActivityStream>()
                .Publish(new IgnoreListPaneShownActivity());
    }
}
