using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.ElementDiagnostics.Diagnostics.ProfileFamilySymbolUnused;
using Revit.Linter.Testing;
using static Revit.Linter.Testing.TestModelBuilder;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class ProfileFamilySymbolTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Unused_profile_symbol_is_reported()
    {
        Document document = _document!;
        FamilySymbol symbol = LoadProfileSymbol(document);
        var diagnostic = new ProfileFamilySymbolUnusedDiagnostic(TestDocumentQueries.Create());

        DiagnosticFeedback feedback = diagnostic.Execute(document, null, symbol).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
    }

    [Test]
    public async Task Only_profile_symbols_are_checked_by_filter()
    {
        // No True-case: a true Profiles symbol cannot be built through the API
        // (profile templates refuse sketch planes and model curves, empty profiles
        // refuse to load, and the Profiles category is missing from family documents).
        // That case needs a checked-in profile .rfa asset.
        Document document = _document!;
        Family family = FamilyTestDocuments.LoadFamilyWithType(Application, document, "LinterT1");
        FamilySymbol plainSymbol = FamilyTestDocuments.FindSymbolByTypeName(document, "LinterT1");
        var filter = new ProfileFamilySymbolUnusedDiagnosticFilter();

        await Assert.That(filter.IsRelevantFor(document, plainSymbol)).IsFalse();
        await Assert.That(filter.IsRelevantFor(document, family)).IsFalse();
    }

    [Test]
    public async Task Check_runs_in_projects_only()
    {
        var filter = new ProfileFamilySymbolUnusedDiagnosticDocumentFilter();
        await Assert.That(filter.IsRelevantFor(_document!)).IsTrue();

        Document familyDocument = FamilyTestDocuments.OpenModelFamilyTemplate(Application);
        try
        {
            await Assert.That(filter.IsRelevantFor(familyDocument)).IsFalse();
        }
        finally
        {
            familyDocument.Close(false);
        }
    }

}
