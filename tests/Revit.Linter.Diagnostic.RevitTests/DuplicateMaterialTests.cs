using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.ElementDiagnostics.Diagnostics.DuplicateMaterial;
using static Revit.Linter.Testing.TestModelBuilder;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class DuplicateMaterialTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Identical_materials_are_reported()
    {
        Document document = _document!;
        Material first = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterDuplicateMaterialA");
        Material second = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterDuplicateMaterialB");
        Material canonical = first.Id < second.Id ? first : second;
        Material duplicate = first.Id < second.Id ? second : first;
        // The test query cache never invalidates: the diagnostic is created after every document
        // change so the signatures are built over the final state.
        var diagnostic = new DuplicateMaterialDiagnostic(TestDocumentQueries.Create());

        DiagnosticFeedback canonicalFeedback = diagnostic.Execute(document, null, canonical).Single();
        DiagnosticFeedback duplicateFeedback = diagnostic.Execute(document, null, duplicate).Single();

        await Assert.That(canonicalFeedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
        await Assert.That(duplicateFeedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That((string)duplicateFeedback.AdditionalMessageArguments!["duplicateName"])
            .IsEqualTo(canonical.Name);
    }

    [Test]
    public async Task Diverged_materials_are_valid()
    {
        Document document = _document!;
        Material first = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterTransparencyMaterialA");
        Material second = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterTransparencyMaterialB");
        SetTransparency(document, second, 50);
        var diagnostic = new DuplicateMaterialDiagnostic(TestDocumentQueries.Create());

        DiagnosticFeedback firstFeedback = diagnostic.Execute(document, null, first).Single();
        DiagnosticFeedback secondFeedback = diagnostic.Execute(document, null, second).Single();

        await Assert.That(firstFeedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
        await Assert.That(secondFeedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Diverged_color_makes_materials_valid()
    {
        // Color is part of the compared settings, so changing only it must separate
        // materials that were duplicates before.
        Document document = _document!;
        Material first = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterColorMaterialA");
        Material second = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterColorMaterialB");
        SetColor(document, second, new Color(10, 20, 30));
        var diagnostic = new DuplicateMaterialDiagnostic(TestDocumentQueries.Create());

        DiagnosticFeedback firstFeedback = diagnostic.Execute(document, null, first).Single();
        DiagnosticFeedback secondFeedback = diagnostic.Execute(document, null, second).Single();

        await Assert.That(firstFeedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
        await Assert.That(secondFeedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Unused_duplicate_fix_deletes_material()
    {
        Document document = _document!;
        Material first = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterFixDuplicateMaterialA");
        Material second = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterFixDuplicateMaterialB");
        Material duplicate = first.Id < second.Id ? second : first;
        ElementId duplicateId = duplicate.Id;
        var fix = new DeleteDuplicateMaterial(TestDocumentQueries.Create());

        bool result = TestModelBuilder.ApplyFix(document, fix, duplicate);

        await Assert.That(result).IsTrue();
        await Assert.That(document.GetElement(duplicateId)).IsNull();
    }

    [Test]
    public async Task Used_duplicate_fix_keeps_material()
    {
        // Deleting a material that geometry still references would break the model, so the fix
        // must refuse the used copy instead of removing it.
        Document document = _document!;
        Material first = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterUsedDuplicateMaterialA");
        Material second = DiagnosticTestModelBuilder.CreateMaterial(document, "LinterUsedDuplicateMaterialB");
        Material duplicate = first.Id < second.Id ? second : first;
        Wall wall = CreateWall(document, 0, 3000);
        AssignSingleLayerMaterial(document, wall, duplicate.Id);
        var fix = new DeleteDuplicateMaterial(TestDocumentQueries.Create());

        bool result = TestModelBuilder.ApplyFix(document, fix, duplicate);

        await Assert.That(result).IsFalse();
        await Assert.That(document.GetElement(duplicate.Id)).IsNotNull();
    }

    private static void SetTransparency(Document document, Material material, int transparency)
    {
        using Transaction transaction = new(document, "Diverge test material");
        transaction.Start();
        material.Transparency = transparency;
        transaction.Commit();
    }

    private static void SetColor(Document document, Material material, Color color)
    {
        using Transaction transaction = new(document, "Diverge test material color");
        transaction.Start();
        material.Color = color;
        transaction.Commit();
    }

}
