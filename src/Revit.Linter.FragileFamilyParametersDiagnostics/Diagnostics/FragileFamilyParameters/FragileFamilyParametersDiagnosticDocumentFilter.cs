namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

internal sealed class FragileFamilyParametersDiagnosticDocumentFilter : IElementDiagnosticDocumentFilter
{
    public ElementDiagnosticId Identity => FragileFamilyParametersDiagnosticIdCollector.FragileFamilyParameters;

    public bool IsRelevantFor(Document document) => document.IsFamilyDocument;
}
