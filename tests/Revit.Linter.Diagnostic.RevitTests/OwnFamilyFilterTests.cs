using Revit.Linter.ElementDiagnostics.Diagnostics.FamilyTypeUnused;
using Revit.Linter.ElementDiagnostics.Diagnostics.FamilyUnused;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class OwnFamilyFilterTests : ModelFamilyDocumentTestBase
{
    [Test]
    public async Task Edited_family_document_is_excluded_from_unused_family_check()
    {
        Document familyDocument = _familyDocument!;
        var filter = new FamilyUnusedDiagnosticDocumentFilter();

        bool relevant = filter.IsRelevantFor(familyDocument);

        await Assert.That(relevant).IsFalse();
    }

    [Test]
    public async Task Nested_symbols_are_checked_in_family_document()
    {
        // The edited family's own types live only in the FamilyManager, never as
        // FamilySymbol elements, so the own-symbol exclusion has no constructible
        // fixture: nested families' symbols prove symbols are still checked here.
        Document document = _familyDocument!;
        FamilySymbol nested = new FilteredElementCollector(document)
            .OfClass(typeof(FamilySymbol))
            .Cast<FamilySymbol>()
            .FirstOrDefault()
            ?? throw new InvalidOperationException("The test family nests no families.");
        var filter = new FamilySymbolUnusedDiagnosticFilter();

        await Assert.That(filter.IsRelevantFor(document, nested)).IsTrue();
    }

    [Test]
    public async Task Loaded_family_is_checked_in_project_document()
    {
        Document projectDocument = Application.NewProjectDocument(UnitSystem.Metric);
        try
        {
            Family family = FamilyTestDocuments.LoadFamilyWithType(Application, projectDocument, "LinterT1");
            var filter = new FamilyUnusedDiagnosticFilter();

            bool relevant = filter.IsRelevantFor(projectDocument, family);

            await Assert.That(relevant).IsTrue();
        }
        finally
        {
            projectDocument.Close(false);
        }
    }

    [Test]
    public async Task Loaded_symbol_is_checked_in_project_document()
    {
        Document projectDocument = Application.NewProjectDocument(UnitSystem.Metric);
        try
        {
            _ = FamilyTestDocuments.LoadFamilyWithType(Application, projectDocument, "LinterT1");
            FamilySymbol symbol = FamilyTestDocuments.FindSymbolByTypeName(projectDocument, "LinterT1");
            var filter = new FamilySymbolUnusedDiagnosticFilter();

            bool relevant = filter.IsRelevantFor(projectDocument, symbol);

            await Assert.That(relevant).IsTrue();
        }
        finally
        {
            projectDocument.Close(false);
        }
    }
}
