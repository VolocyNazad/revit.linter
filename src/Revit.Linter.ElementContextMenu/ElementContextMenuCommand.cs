using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;
#if NET
using System.Runtime.Loader;
#endif
using Toolkit.AssemblyResolver;

namespace Revit.Linter.ElementContextMenu;

/// <summary>Runs the fix or ignore chosen from the Revit element context menu.</summary>
public abstract class ElementContextMenuCommand : IExternalCommand
{
    /// <summary>Gets the zero-based index of the menu entry this command runs.</summary>
    protected abstract int SlotIndex { get; }

    /// <summary>Runs the action the menu entry at <see cref="SlotIndex"/> offers.</summary>
    protected abstract void ExecuteAction(
        IElementContextMenuActions actions, ElementContextMenuActions available);

    /// <inheritdoc />
    public Result Execute(
        ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        Type commandType = GetType();
#if NET
        if (AssemblyLoadContext.GetLoadContext(commandType.Assembly) == AssemblyLoadContext.Default)
        {
            using (ResolveHelper.BeginAssemblyResolveScope(commandType))
            {
                ExecuteCommand();
            }
        }
        else
        {
            ExecuteCommand();
        }
#else
        using (ResolveHelper.BeginAssemblyResolveScope(commandType))
        {
            ExecuteCommand();
        }
#endif

        return Result.Succeeded;
    }

    private void ExecuteCommand()
    {
        IElementContextMenuActions? actions = ElementContextMenuCommandContext.Actions;
        if (actions is null)
        {
            ElementContextMenuCommandContext.LogNotInitialized();
            return;
        }

        try
        {
            ExecuteAction(actions, actions.GetActions());
        }
        catch (Exception exception)
        {
            ElementContextMenuCommandContext.LogFailure(exception);
        }
    }
}
