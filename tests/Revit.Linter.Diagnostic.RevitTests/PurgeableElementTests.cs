using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.ElementDiagnostics.Diagnostics.PurgeableElementUnused;
using Revit.Linter.Testing;
using static Revit.Linter.Testing.TestModelBuilder;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class PurgeableElementTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Duplicated_wall_type_is_reported()
    {
        Document document = _document!;
        Wall wall = CreateWall(document, 0, 3000);
        WallType duplicate = DuplicateWallType(document, wall.WallType);
        var diagnostic = new PurgeableElementUnusedDiagnostic(TestDocumentQueries.Create());

        DiagnosticFeedback feedback = diagnostic.Execute(document, null, duplicate).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
    }

    [Test]
    public async Task Used_wall_type_is_valid()
    {
        Document document = _document!;
        Wall wall = CreateWall(document, 0, 3000);
        var diagnostic = new PurgeableElementUnusedDiagnostic(TestDocumentQueries.Create());

        DiagnosticFeedback feedback = diagnostic.Execute(document, null, wall.WallType).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    // Families and their types are purgeable too: RVT003 reports them even though FamilyUnused
    // and FamilyTypeUnused have dedicated diagnostics, so the overlap is intentional.
    [Test]
    public async Task Unused_family_type_is_reported()
    {
        Document document = _document!;
        Family family = FamilyTestDocuments.LoadFamilyWithType(Application, document, "LinterT1");
        FamilySymbol symbol = (FamilySymbol)document.GetElement(family.GetFamilySymbolIds().First());
        var diagnostic = new PurgeableElementUnusedDiagnostic(TestDocumentQueries.Create());

        DiagnosticFeedback feedback = diagnostic.Execute(document, null, symbol).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
    }

    [Test]
    public async Task Filter_does_not_exclude_family_elements()
    {
        Document document = _document!;
        Wall wall = CreateWall(document, 0, 3000);
        Family family = FamilyTestDocuments.LoadFamilyWithType(Application, document, "LinterT1");
        var filter = new PurgeableElementUnusedDiagnosticFilter();

        await Assert.That(filter.IsRelevantFor(document, wall.WallType)).IsTrue();
        await Assert.That(filter.IsRelevantFor(document, family)).IsTrue();
    }

    [Test]
    public async Task Check_runs_in_any_document()
    {
        var filter = new PurgeableElementUnusedDiagnosticDocumentFilter();
        await Assert.That(filter.IsRelevantFor(_document!)).IsTrue();

        Document familyDocument = FamilyTestDocuments.OpenModelFamilyTemplate(Application);
        try
        {
            await Assert.That(filter.IsRelevantFor(familyDocument)).IsTrue();
        }
        finally
        {
            familyDocument.Close(false);
        }
    }

    private static WallType DuplicateWallType(Document document, WallType source)
    {
        using Transaction transaction = new(document, "Duplicate test wall type");
        transaction.Start();
        WallType duplicate = (WallType)source.Duplicate("LinterUnusedType");
        transaction.Commit();
        return duplicate;
    }
}
