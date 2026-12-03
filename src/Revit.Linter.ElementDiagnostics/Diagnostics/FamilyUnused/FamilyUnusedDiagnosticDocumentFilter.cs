namespace Revit.Linter.ElementDiagnostics.Diagnostics.FamilyUnused;

/// <summary>Runs the unused-family check in project documents only.</summary>
/// <remarks>
/// In a family document a nested family is a definition, not a placed family. It can be loaded for a Family
/// Type parameter and selected when the family is placed in a project, so no instance in the family document
/// does not mean the family is unused.
/// </remarks>
internal sealed class FamilyUnusedDiagnosticDocumentFilter : IElementDiagnosticDocumentFilter
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.FamilyUnused;

    public bool IsRelevantFor(Document document) => !document.IsFamilyDocument;
}
