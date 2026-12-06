using Autodesk.Revit.DB;
using Revit.Linter.ElementDependencyDefiners.Abstractions;
using Revit.Linter.ElementDependencyDefiners.Infrastructure;
using System.Diagnostics.CodeAnalysis;

namespace Revit.Linter.ElementDependencyDefiners;

/// <summary>
/// Resolves the type of the MEP curve that hosts an insulation or lining element.
/// </summary>
[SuppressMessage("SonarAnalyzer", "S101", Justification = "MEP is a standard abbreviation")]
public class MEPCurveHostTypeDependencyDefiner : IElementsDependencyDefiner
{
    /// <inheritdoc />
    public IElementsDependencyDefiner Inversed => DefinerInstance<InstanceInsulationsDependencyDefiner>.Value;

    /// <inheritdoc />
    public IEnumerable<Element> All(Element element)
    {
        if (!MepCurveHostResolver.TryGet(element, out Element? host)) return [];
        ElementType? type = host.FindElementType();
        return type is null ? [] : [type];
    }

    /// <inheritdoc />
    public Element? FirstOrDefault(Element element) =>
        MepCurveHostResolver.TryGet(element, out Element? host) ? host.FindElementType() : null;
}
