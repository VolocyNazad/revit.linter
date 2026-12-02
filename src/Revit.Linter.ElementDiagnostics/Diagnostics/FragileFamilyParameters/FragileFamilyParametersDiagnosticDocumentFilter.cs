namespace Revit.Linter.ElementDiagnostics.Diagnostics.FragileFamilyParameters;

internal sealed class FragileFamilyParametersDiagnosticDocumentFilter : IElementDiagnosticDocumentFilter
{
    public ElementDiagnosticId Identity => ElementDiagnosticIdCollector.FragileFamilyParameters;

    public bool IsRelevantFor(Document document) => document.IsFamilyDocument;
}
