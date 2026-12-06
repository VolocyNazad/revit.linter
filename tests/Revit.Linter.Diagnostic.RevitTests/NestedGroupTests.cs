using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.ElementDiagnostics.Diagnostics.GroupNested;
using static Revit.Linter.Testing.TestModelBuilder;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class NestedGroupTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Top_level_group_is_valid()
    {
        Document document = _document!;
        Group group = CreateGroup(document);
        var diagnostic = new GroupNestedDiagnostic();

        DiagnosticFeedback feedback = diagnostic.Execute(document, null, group).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.Valid);
    }

    [Test]
    public async Task Nested_group_is_reported()
    {
        Document document = _document!;
        Group inner = CreateGroup(document);
        CreateOuterGroup(document, inner);
        inner = (Group)document.GetElement(inner.Id)
            ?? throw new InvalidOperationException("The test inner group was not found.");
        var diagnostic = new GroupNestedDiagnostic();

        DiagnosticFeedback feedback = diagnostic.Execute(document, null, inner).Single();

        await Assert.That(feedback.Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
    }

    [Test]
    public async Task Only_groups_are_checked_by_filter()
    {
        Document document = _document!;
        Group group = CreateGroup(document);
        Element member = new FilteredElementCollector(document)
            .OfClass(typeof(DirectShape))
            .Cast<DirectShape>()
            .First();
        var filter = new GroupNestedDiagnosticFilter();

        await Assert.That(filter.IsRelevantFor(document, group)).IsTrue();
        await Assert.That(filter.IsRelevantFor(document, member)).IsFalse();
    }

    [Test]
    public async Task Check_runs_in_any_document()
    {
        var filter = new GroupNestedDiagnosticDocumentFilter();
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

}
