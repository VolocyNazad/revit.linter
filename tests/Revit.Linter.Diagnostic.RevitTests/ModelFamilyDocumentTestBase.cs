namespace Revit.Linter.Diagnostic.RevitTests;

/// <summary>Shared fixture for the diagnostic tests that need a model family document.</summary>
public abstract class ModelFamilyDocumentTestBase : FamilyDocumentTestBase
{
    private protected override Document OpenFamilyDocument() =>
        FamilyTestDocuments.OpenModelFamilyTemplate(Application);
}
