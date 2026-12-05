namespace Revit.Linter.Diagnostic.RevitTests;

/// <summary>
/// Shared fixture for the diagnostic tests that work on a fresh family document. The derived class
/// chooses the family template.
/// </summary>
public abstract class FamilyDocumentTestBase : RevitApiTest
{
    private protected Document? _familyDocument;

    private protected abstract Document OpenFamilyDocument();

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateDocument() => _familyDocument = OpenFamilyDocument();

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseDocument() => _familyDocument?.Close(false);
}
