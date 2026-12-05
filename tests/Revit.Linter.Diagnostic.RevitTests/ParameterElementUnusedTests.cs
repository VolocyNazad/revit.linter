using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.ElementDiagnostics.Diagnostics.ParameterElementUnused;
using Revit.Linter.Testing;
using static Revit.Linter.Testing.TestModelBuilder;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class ParameterElementUnusedTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Unreferenced_global_parameter_is_reported()
    {
        Document document = _document!;
        GlobalParameter parameter = CreateGlobalParameter(document);
        var diagnostic = new ParameterElementUnusedDiagnostic(TestDocumentQueries.Create());

        DiagnosticFeedback feedback = diagnostic.Execute(document, null, parameter).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
    }

    [Test]
    public async Task Only_parameter_elements_are_checked_by_filter()
    {
        Document document = _document!;
        GlobalParameter parameter = CreateGlobalParameter(document);
        Level level = CreateLevel(document);
        var filter = new ParameterElementUnusedDiagnosticFilter();

        await Assert.That(filter.IsRelevantFor(document, parameter)).IsTrue();
        await Assert.That(filter.IsRelevantFor(document, level)).IsFalse();
    }

    [Test]
    public async Task Check_runs_in_projects_only()
    {
        var filter = new ParameterElementUnusedDiagnosticDocumentFilter();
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

    private static GlobalParameter CreateGlobalParameter(Document document)
    {
        using Transaction transaction = new(document, "Create test global parameter");
        transaction.Start();
#if IS2021
        GlobalParameter parameter = GlobalParameter.Create(document, "LinterParameter", ParameterType.Text);
#else
        GlobalParameter parameter = GlobalParameter.Create(document, "LinterParameter", SpecTypeId.String.Text);
#endif
        transaction.Commit();
        return parameter;
    }

}
