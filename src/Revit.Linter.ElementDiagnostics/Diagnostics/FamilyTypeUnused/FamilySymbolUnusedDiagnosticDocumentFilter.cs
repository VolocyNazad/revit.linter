namespace Revit.Linter.ElementDiagnostics.Diagnostics.FamilyTypeUnused;

/// <summary>Runs the unused-family-type check in project documents only.</summary>
/// <remarks>
/// In a family document a family type is a definition, not a usage. It becomes available when the family is
/// loaded into a project, and a Family Type parameter can select it. A type catalog keeps the types outside
/// the family file, so no instance in the family document does not mean the type is unused.
/// </remarks>
internal sealed class FamilySymbolUnusedDiagnosticDocumentFilter : IElementDiagnosticDocumentFilter
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.FamilySymbolUnused;

    public bool IsRelevantFor(Document document) => !document.IsFamilyDocument;
}
