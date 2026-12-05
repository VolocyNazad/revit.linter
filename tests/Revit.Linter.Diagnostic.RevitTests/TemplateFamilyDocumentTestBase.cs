namespace Revit.Linter.Diagnostic.RevitTests;

/// <summary>Shared fixture for the diagnostic tests that need the first installed family template.</summary>
public abstract class TemplateFamilyDocumentTestBase : FamilyDocumentTestBase
{
    private protected override Document OpenFamilyDocument() =>
        FamilyTestDocuments.OpenTemplateFamily(Application);
}
