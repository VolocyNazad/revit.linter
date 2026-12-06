using Revit.Linter.ElementDiagnostics.Diagnostics.ProfileFamilySymbolUnused;
using static Revit.Linter.Testing.TestModelBuilder;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class ProfileSymbolFixTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Delete_unused_profile_symbol_removes_symbol()
    {
        Document document = _document!;
        FamilySymbol symbol = LoadProfileSymbol(document);
        ElementId symbolId = symbol.Id;
        var fix = new DeleteUnusedProfileSymbol();

        bool result;
        using (Transaction transaction = new(document, "Delete test profile symbol"))
        {
            transaction.Start();
            result = fix.Execute(symbol);
            transaction.Commit();
        }

        await Assert.That(fix.Identity.Code).IsEqualTo("SHRD0023");
        await Assert.That(result).IsTrue();
        await Assert.That(document.GetElement(symbolId)).IsNull();
    }

}
