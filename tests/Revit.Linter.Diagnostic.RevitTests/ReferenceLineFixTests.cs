using Revit.Linter.ElementDiagnostics.Diagnostics.ReferenceLineUnused;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class ReferenceLineFixTests : ModelFamilyDocumentTestBase
{
    [Test]
    public async Task Delete_unused_line_removes_line()
    {
        Document document = _familyDocument!;
        ModelCurve line;
        using (Transaction transaction = new(document, "Create test reference line"))
        {
            transaction.Start();
            line = DiagnosticTestModelBuilder.CreateReferenceLine(document, new XYZ(0, 0, 0), new XYZ(0, 10, 0));
            transaction.Commit();
        }
        ElementId lineId = line.Id;
        var fix = new DeleteUnusedReferenceLine();

        bool result = TestModelBuilder.ApplyFix(document, fix, line);

        await Assert.That(fix.Identity.Code).IsEqualTo("SHRD0029");
        await Assert.That(result).IsTrue();
        await Assert.That(document.GetElement(lineId)).IsNull();
    }

}
