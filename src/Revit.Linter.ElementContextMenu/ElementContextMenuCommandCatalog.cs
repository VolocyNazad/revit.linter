#if AFTER2025
namespace Revit.Linter.ElementContextMenu;

/// <summary>Maps the entries of the element context menu to the external commands that run them.</summary>
/// <remarks>
/// Revit starts a context menu item by the full class name of an external command and passes no
/// argument, so every menu slot has its own command class. The classes are ordered by name so the
/// slot index matches the menu item index.
/// </remarks>
internal static class ElementContextMenuCommandCatalog
{
    private static readonly Type[] FixCommandTypes = FindCommands(typeof(ElementContextMenuFixCommand));
    private static readonly Type[] IgnoreCommandTypes = FindCommands(typeof(ElementContextMenuIgnoreCommand));
    private static readonly string AssemblyLocation = typeof(ElementContextMenuCommandCatalog).Assembly.Location;

    internal static string AssemblyPath => AssemblyLocation;

    internal const int ActionScopeCount = ElementContextMenuActionExecutor.ScopeCount;

    internal static int FixCommandCount => FixCommandTypes.Length;

    internal static int IgnoreCommandCount => IgnoreCommandTypes.Length;

    internal static int FixItemCount => FixCommandCount / ActionScopeCount;

    internal static int IgnoreItemCount => IgnoreCommandCount / ActionScopeCount;

    internal static Type GetFixCommandType(int slot) => FixCommandTypes[slot];

    internal static Type GetIgnoreCommandType(int slot) => IgnoreCommandTypes[slot];

    private static Type[] FindCommands(Type baseType) =>
        [.. typeof(ElementContextMenuCommandCatalog).Assembly.GetTypes()
            .Where(type => type.IsSubclassOf(baseType) && !type.IsAbstract)
            .OrderBy(type => type.Name, StringComparer.Ordinal)];
}
#endif


