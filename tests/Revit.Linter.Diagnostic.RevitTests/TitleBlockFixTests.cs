using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.ElementDiagnostics.Diagnostics.SheetWithMultipleTitleBlocks;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class TitleBlockFixTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Keep_first_title_block_deletes_extras()
    {
        Document document = _document!;
        ViewSheet sheet = DiagnosticTestModelBuilder.CreateSheet(document);
        FamilyTestDocuments.PlaceTitleBlocks(document, sheet, 2);
        var fix = new KeepFirstTitleBlock();

        await Assert.That(fix is IElementFixConfirmation).IsTrue();
        await Assert.That(fix is IElementFixConfirmationDetails).IsTrue();
        ElementId keptId = sheet.GetDependentElements(
            new ElementCategoryFilter(BuiltInCategory.OST_TitleBlocks))[0];
        string keptName = document.GetElement(keptId)!.Name;
        string warning = ((IElementFixConfirmationDetails)fix).GetConfirmationMessage(sheet);
        await Assert.That(warning.Contains(keptName, StringComparison.Ordinal)).IsTrue();
        await Assert.That(warning.Contains(keptId.ToString(), StringComparison.Ordinal)).IsTrue();

        bool result = TestModelBuilder.ApplyFix(document, fix, sheet);

        await Assert.That(fix.Identity.Code).IsEqualTo("SHRD0020");
        await Assert.That(result).IsTrue();
        await Assert.That(CountTitleBlocks(document)).IsEqualTo(1);
    }

    [Test]
    public async Task Single_title_block_is_kept()
    {
        Document document = _document!;
        ViewSheet sheet = DiagnosticTestModelBuilder.CreateSheet(document);
        FamilyTestDocuments.PlaceTitleBlocks(document, sheet, 1);
        var fix = new KeepFirstTitleBlock();

        bool result = TestModelBuilder.ApplyFix(document, fix, sheet);

        await Assert.That(result).IsFalse();
        await Assert.That(CountTitleBlocks(document)).IsEqualTo(1);
    }

    private static int CountTitleBlocks(Document document) =>
        new FilteredElementCollector(document)
            .OfCategory(BuiltInCategory.OST_TitleBlocks)
            .WhereElementIsNotElementType()
            .GetElementCount();
}
