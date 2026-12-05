namespace Revit.Linter.ElementVisualization.RevitTests;

/// <summary>Shared fixture for the element visualization tests that need only a project document.</summary>
public abstract class ProjectDocumentTestBase : RevitApiTest
{
    private protected Document? _document;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateDocument() => _document = Application.NewProjectDocument(UnitSystem.Metric);

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseDocument() => _document?.Close(false);
}
