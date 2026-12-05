using Autodesk.Revit.DB;
using System.Diagnostics.CodeAnalysis;

namespace Revit.Linter.ElementDependencyDefiners.Infrastructure;

/// <summary>Resolves the MEP curve that hosts an insulation or lining element.</summary>
internal static class MepCurveHostResolver
{
    /// <summary>Finds the host element of an insulation or lining element.</summary>
    /// <param name="element">The element to inspect.</param>
    /// <param name="host">The host element when the call returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the element is insulation or lining with a readable host.</returns>
    public static bool TryGet(Element element, [NotNullWhen(true)] out Element? host)
    {
        host = null;
        if (element is not InsulationLiningBase insulation) return false;

        ElementId hostId = insulation.HostElementId;
        if (hostId is null) return false;

        host = element.GetElementHere(hostId);
        return host is not null;
    }
}
