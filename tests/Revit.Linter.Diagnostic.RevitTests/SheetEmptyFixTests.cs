using Revit.Linter.ElementDiagnostics.Diagnostics.SheetEmpty;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class SheetEmptyFixTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Delete_empty_sheet_removes_sheet()
    {
        Document document = _document!;
        ViewSheet sheet;
        using (Transaction transaction = new(document, "Create test sheet"))
        {
            transaction.Start();
            sheet = ViewSheet.Create(document, ElementId.InvalidElementId);
            transaction.Commit();
        }
        ElementId sheetId = sheet.Id;
        var fix = new DeleteEmptySheet();

        bool result = TestModelBuilder.ApplyFix(document, fix, sheet);

        await Assert.That(fix.Identity.Code).IsEqualTo("SHRD0017");
        await Assert.That(result).IsTrue();
        await Assert.That(document.GetElement(sheetId)).IsNull();
    }
}
