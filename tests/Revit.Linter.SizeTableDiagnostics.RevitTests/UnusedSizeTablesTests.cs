using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.SizeTableDiagnostics.Diagnostics.UnusedSizeTables;
using Revit.Linter.Testing;

namespace Revit.Linter.SizeTableDiagnostics.RevitTests;

public sealed class UnusedSizeTablesTests : SizeTableDocumentTestBase
{
    [Test]
    public async Task Project_document_is_not_relevant()
    {
        var filter = new UnusedSizeTablesDiagnosticFilter();

        await Assert.That(filter.IsRelevantFor(ProjectDocument!)).IsFalse();
    }

    [Test]
    public async Task Family_without_tables_has_no_findings()
    {
        await Assert.That(FamilyDocument).IsNotNull();

        IReadOnlyList<DiagnosticFeedback> feedback = CreateDiagnostic().Execute(FamilyDocument!).ToArray();

        await Assert.That(feedback).IsEmpty();
    }

    [Test]
    public async Task Imported_but_unreferenced_table_is_reported()
    {
        await Assert.That(FamilyDocument).IsNotNull();
        string tableName = SizeTableTestDocuments.ImportTable(
            FamilyDocument!, SizeTableTestDocuments.ProbeTableCsv);

        IReadOnlyList<DiagnosticFeedback> feedback = CreateDiagnostic().Execute(FamilyDocument!).ToArray();

        await Assert.That(feedback.Count()).IsEqualTo(1);
        await Assert.That(feedback[0].Verdict).IsEqualTo(DiagnosticVerdict.NotValid);
        await Assert.That((string)feedback[0].AdditionalMessageArguments!["tableName"]).IsEqualTo(tableName);
    }

    [Test]
    public async Task Table_named_by_an_unused_parameter_is_reported()
    {
        await Assert.That(FamilyDocument).IsNotNull();
        Document familyDocument = FamilyDocument!;
        string tableName = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        SizeTableTestDocuments.EnsureCurrentType(familyDocument);
        FamilyParameter tableNameParameter = SizeTableTestDocuments.AddTextParameter(familyDocument, "TableName");
        SizeTableTestDocuments.SetText(familyDocument, tableNameParameter, tableName);

        IReadOnlyList<DiagnosticFeedback> feedback = CreateDiagnostic().Execute(familyDocument).ToArray();

        await Assert.That(feedback.Count()).IsEqualTo(1);
        await Assert.That((string)feedback[0].AdditionalMessageArguments!["tableName"]).IsEqualTo(tableName);
    }

    [Test]
    public async Task Table_referenced_by_literal_formula_is_not_reported()
    {
        await AssertLiteralTableReferenceIsClean(CreateDiagnostic());

    }

    [Test]
    public async Task Table_referenced_by_table_name_parameter_is_not_reported()
    {
        await Assert.That(FamilyDocument).IsNotNull();
        Document familyDocument = FamilyDocument!;
        string tableName = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        SizeTableTestDocuments.EnsureCurrentType(familyDocument);
        FamilyParameter tableNameParameter = SizeTableTestDocuments.AddTextParameter(familyDocument, "TableName");
        SizeTableTestDocuments.SetText(familyDocument, tableNameParameter, tableName);
        FamilyParameter result = SizeTableTestDocuments.AddLengthParameter(familyDocument, "L");
        SizeTableTestDocuments.SetFormula(
            familyDocument, result, "size_lookup(TableName, \"Length\", Width, Length)");

        IReadOnlyList<DiagnosticFeedback> feedback = CreateDiagnostic().Execute(familyDocument).ToArray();

        await Assert.That(feedback).IsEmpty();
    }

    [Test]
    public async Task Table_with_unresolved_formula_reference_is_not_reported()
    {
        await Assert.That(FamilyDocument).IsNotNull();
        CreateTwoTablesWithExpressionFormula();

        IReadOnlyList<DiagnosticFeedback> feedback = CreateDiagnostic().Execute(FamilyDocument!).ToArray();

        await Assert.That(feedback).IsEmpty();
    }

    private static UnusedSizeTablesDiagnostic CreateDiagnostic() =>
        new();
}
