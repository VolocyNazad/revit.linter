using Microsoft.Extensions.Logging;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;

namespace Revit.Linter.ElementContextMenu;

/// <summary>Supplies the fix and ignore actions to the external commands Revit starts from the context menu.</summary>
/// <remarks>
/// Revit instantiates a context menu command by its class name without arguments, so the registration passes
/// the actions and logger resolved from dependency injection to this context.
/// </remarks>
internal static class ElementContextMenuCommandContext
{
    private static IElementContextMenuActions? _actions;
    private static ILogger? _logger;

    public static IElementContextMenuActions? Actions => _actions;

    public static void Configure(IElementContextMenuActions actions, ILogger? logger)
    {
        _actions = actions;
        _logger = logger;
    }

    public static void LogNotInitialized() =>
        _logger?.LogWarning("The element context menu actions are not initialized");

    public static void LogFailure(Exception exception) =>
        _logger?.LogError(exception, "Failed to run the element context menu command");
}


