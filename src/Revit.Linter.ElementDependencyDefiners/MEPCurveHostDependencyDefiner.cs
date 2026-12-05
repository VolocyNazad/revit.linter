using Autodesk.Revit.DB;
using Revit.Linter.ElementDependencyDefiners.Abstractions;
using Revit.Linter.ElementDependencyDefiners.Infrastructure;
using System.Diagnostics.CodeAnalysis;

namespace Revit.Linter.ElementDependencyDefiners;

/// <summary>
/// Resolves the MEP curve that hosts an insulation or lining element.
/// </summary>
[SuppressMessage("SonarAnalyzer", "S101", Justification = "MEP is a standard abbreviation")]
public class MEPCurveHostDependencyDefiner : IElementsDependencyDefiner
{
    /// <inheritdoc />
    public IElementsDependencyDefiner Inversed => DefinerInstance<InsulationsDependencyDefiner>.Value;

    /// <inheritdoc />
    public IEnumerable<Element> All(Element element) =>
        MepCurveHostResolver.TryGet(element, out Element? host) ? [host] : [];

    /// <inheritdoc />
    public Element? FirstOrDefault(Element element) =>
        MepCurveHostResolver.TryGet(element, out Element? host) ? host : null;
}
