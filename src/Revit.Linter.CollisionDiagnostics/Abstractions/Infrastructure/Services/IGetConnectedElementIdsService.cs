namespace Revit.Linter.CollisionDiagnostics.Abstractions.Infrastructure.Services;

internal interface IGetConnectedElementIdsService
{
    /// <summary>
    /// Returns the identifiers of the elements joined to <paramref name="element"/> by MEP connectors
    /// together with the insulation and lining placed on those elements.
    /// </summary>
    /// <param name="element">The element whose connection circle is collected.</param>
    /// <param name="includeNestedFamilies">
    /// Whether a connected element contributes its whole family tree and the insulation and lining of
    /// that tree, and whether connectors of the element's ancestors are read.
    /// </param>
    /// <remarks>
    /// An insulation or lining element is checked through its host, because the host holds the
    /// connector joint. The result is cached per document: connector references do not depend on the view.
    /// The returned set is owned by the cache and must not be modified.
    /// </remarks>
    HashSet<long> Execute(Element element, bool includeNestedFamilies = false);
}
