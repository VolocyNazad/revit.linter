#if AFTER2025
using Autodesk.Revit.UI;
using Microsoft.Extensions.Logging;
using Revit.Context.Abstractions.Services;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;

namespace Revit.Linter.ElementContextMenu;

/// <summary>Registers the Revit Linter element context menu with the running Revit application.</summary>
internal sealed class ElementContextMenuRegistration(
    IRevitUiContext revitContext,
    IElementContextMenuActions actions,
    ILogger<ElementContextMenuRegistration> logger)
{
    /// <summary>Registers the context menu creator with the running Revit application.</summary>
    /// <remarks>
    /// Revit shows the string passed to RegisterContextMenu as the title of the submenu that holds the items
    /// the creator adds, so the registration passes the localized diagnostics title there.
    /// A registration failure is logged and never stops the add-in from starting.
    /// </remarks>
    public void Register()
    {
        try
        {
            UIControlledApplication? application = revitContext.UIControlledApplication;
            if (application is null)
            {
                logger.LogWarning(
                    "The Revit context is not initialized; the element context menu is not registered");
                return;
            }

            ElementContextMenuCommandContext.Configure(actions, logger);
            application.RegisterContextMenu(actions.MenuTitle, new ElementContextMenuCreator(actions, logger));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to register the Revit Linter element context menu");
        }
    }
}
#else
namespace Revit.Linter.ElementContextMenu;

/// <summary>Registers the Revit Linter element context menu with the running Revit application.</summary>
internal sealed class ElementContextMenuRegistration
{
    /// <summary>Does nothing on Revit versions without a context menu API for add-ins.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "SonarAnalyzer",
        "S2325",
        Justification = "The host resolves the adapter and calls Register on the instance on every Revit version.")]
    public void Register()
    {
        // Revit 2021-2024 has no context menu API for add-ins.
    }
}
#endif

