using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.Diagnostic.RevitTests;

/// <summary>Shared fixture for the diagnostic tests that work on a fresh project document.</summary>
public abstract class ProjectDocumentTestBase : RevitApiTest
{
    private protected Document? _document;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateDocument() => _document = Application.NewProjectDocument(UnitSystem.Metric);

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseDocument() => _document?.Close(false);

    private protected static FamilyInstance PlaceInstance(
        Autodesk.Revit.ApplicationServices.Application application, Document document, Level level)
    {
        Family family = FamilyTestDocuments.LoadFamilyWithType(application, document, "LinterT1");
        FamilySymbol symbol = new FilteredElementCollector(document)
            .OfClass(typeof(FamilySymbol))
            .Cast<FamilySymbol>()
            .First(candidate => candidate.Family.Id == family.Id);
        using Transaction transaction = new(document, "Place test family instance");
        transaction.Start();
        FamilyInstance instance = FamilyTestDocuments.PlaceInstance(document, symbol, level, XYZ.Zero);
        transaction.Commit();
        return instance;
    }
}
