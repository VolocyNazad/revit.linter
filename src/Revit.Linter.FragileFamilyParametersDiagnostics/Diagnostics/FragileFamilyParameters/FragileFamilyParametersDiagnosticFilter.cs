namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

internal sealed class FragileFamilyParametersDiagnosticFilter : IElementDiagnosticFilter
{
    public ElementDiagnosticId Identity => FragileFamilyParametersDiagnosticIdCollector.FragileFamilyParameters;

    // Nested loaded families have their own parameters, invisible to the host FamilyManager:
    // only the owning family is checked.
    public bool IsRelevantFor(Document document, Element element) =>
        document.IsFamilyDocument && element is Family && element.Id == document.OwnerFamily.Id;
}
