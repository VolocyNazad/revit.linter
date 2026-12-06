using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Testing;

namespace Revit.Linter.SizeTableDiagnostics.RevitTests;

/// <summary>
/// Shared fixture for the size table tests: a project document for the relevance checks and a family
/// document built from the installed template for the checks that read size tables.
/// </summary>
public abstract class SizeTableDocumentTestBase : RevitApiTest
{
    private Document? _projectDocument;
    private Document? _familyDocument;

    private protected Document? ProjectDocument => _projectDocument;

    private protected Document? FamilyDocument => _familyDocument;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateDocuments()
    {
        _projectDocument = Application.NewProjectDocument(UnitSystem.Metric);
        _familyDocument = TestFamilyDocuments.OpenTemplateFamily(Application);
    }

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseDocuments()
    {
        _projectDocument?.Close(false);
        _familyDocument?.Close(false);
    }

    /// <summary>
    /// Builds a family whose formula references a table by literal name and asserts the diagnostic
    /// reports no findings.
    /// </summary>
    /// <param name="diagnostic">The size table diagnostic to run.</param>
    private protected async Task AssertLiteralTableReferenceIsClean(IDocumentDiagnostic diagnostic)
    {
        await Assert.That(FamilyDocument).IsNotNull();
        Document familyDocument = FamilyDocument!;
        string tableName = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        SizeTableTestDocuments.EnsureCurrentType(familyDocument);
        FamilyParameter result = SizeTableTestDocuments.AddLengthParameter(familyDocument, "L");
        SizeTableTestDocuments.SetFormula(
            familyDocument, result, $"size_lookup(\"{tableName}\", \"Length\", Width, Length)");

        IReadOnlyList<DiagnosticFeedback> feedback = diagnostic.Execute(familyDocument).ToArray();

        await Assert.That(feedback).IsEmpty();
    }

    /// <summary>Builds a family formula that references one table by its literal name.</summary>
    /// <returns>The imported table name.</returns>
    private protected string CreateLiteralTableReference()
    {
        Document familyDocument = FamilyDocument!;
        string tableName = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        SizeTableTestDocuments.EnsureCurrentType(familyDocument);
        FamilyParameter result = SizeTableTestDocuments.AddLengthParameter(familyDocument, "L");
        SizeTableTestDocuments.SetFormula(
            familyDocument, result, $"size_lookup(\"{tableName}\", \"Length\", Width, Length)");
        return tableName;
    }

    /// <summary>Builds a family formula that reads the table name from a text parameter.</summary>
    /// <returns>The imported table name and the parameter that holds it.</returns>
    private protected (string TableName, FamilyParameter TableParameter) CreateTableParameterReference()
    {
        Document familyDocument = FamilyDocument!;
        string tableName = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        SizeTableTestDocuments.EnsureCurrentType(familyDocument);
        FamilyParameter table = SizeTableTestDocuments.AddTextParameter(familyDocument, "Table");
        SizeTableTestDocuments.SetText(familyDocument, table, tableName);
        FamilyParameter result = SizeTableTestDocuments.AddLengthParameter(familyDocument, "L");
        SizeTableTestDocuments.SetFormula(
            familyDocument, result, "size_lookup(Table, \"Length\", Width, Length)");
        return (tableName, table);
    }

    /// <summary>Builds a family formula whose table argument is an if expression over two tables.</summary>
    /// <param name="columnArgument">The second argument of the size lookup call.</param>
    private protected void CreateTwoTablesWithExpressionFormula(string columnArgument = "\"Length\"")
    {
        Document familyDocument = FamilyDocument!;
        string firstTable = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        string secondTable = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        SizeTableTestDocuments.EnsureCurrentType(familyDocument);
        FamilyParameter result = SizeTableTestDocuments.AddLengthParameter(familyDocument, "L");
        SizeTableTestDocuments.SetFormula(
            familyDocument,
            result,
            $"size_lookup(if(Length > 0 mm, \"{firstTable}\", \"{secondTable}\"), {columnArgument}, Width, Length)");
    }

    /// <summary>
    /// Builds two family types that read the table and the column from text parameters, so the
    /// table and column pairing differs per type.
    /// </summary>
    /// <returns>The second table name, which a test can replace to remove a column.</returns>
    private protected string CreateTwoTypesWithTableAndHeaderParameters()
    {
        Document familyDocument = FamilyDocument!;
        string firstTable = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        SizeTableTestDocuments.AddLengthParameter(familyDocument, "Depth");
        string secondTable = SizeTableTestDocuments.ImportTable(
            familyDocument, ",Length##length##millimeters,Depth##length##millimeters\nS,100,50\n");
        SizeTableTestDocuments.EnsureCurrentType(familyDocument);
        FamilyManager familyManager = familyDocument.FamilyManager;
        FamilyType firstType = familyManager.CurrentType!;
        FamilyType secondType = SizeTableTestDocuments.AddType(familyDocument, "SecondType");
        FamilyParameter tableName = SizeTableTestDocuments.AddTextParameter(familyDocument, "TableName");
        FamilyParameter header = SizeTableTestDocuments.AddTextParameter(familyDocument, "Header");
        SizeTableTestDocuments.SetText(familyDocument, firstType, tableName, firstTable);
        SizeTableTestDocuments.SetText(familyDocument, firstType, header, "Width");
        SizeTableTestDocuments.SetText(familyDocument, secondType, tableName, secondTable);
        SizeTableTestDocuments.SetText(familyDocument, secondType, header, "Depth");
        FamilyParameter result = SizeTableTestDocuments.AddLengthParameter(familyDocument, "L");
        SizeTableTestDocuments.SetFormula(
            familyDocument, result, "size_lookup(TableName, Header, Length, Length)");
        return secondTable;
    }

    /// <summary>Builds a family formula whose column argument is a text parameter.</summary>
    /// <param name="instance">Whether the header and result parameters are instance parameters.</param>
    /// <returns>The imported table name and the parameter that holds the header.</returns>
    private protected (string TableName, FamilyParameter Header) CreateHeaderParameterFormula(bool instance)
    {
        Document familyDocument = FamilyDocument!;
        string tableName = SizeTableTestDocuments.ImportTable(
            familyDocument, SizeTableTestDocuments.ProbeTableCsv);
        SizeTableTestDocuments.EnsureCurrentType(familyDocument);
        FamilyParameter header = instance
            ? SizeTableTestDocuments.AddInstanceTextParameter(familyDocument, "HeaderInstance")
            : SizeTableTestDocuments.AddTextParameter(familyDocument, "Header");
        SizeTableTestDocuments.SetText(familyDocument, header, "Length");
        FamilyParameter result = instance
            ? SizeTableTestDocuments.AddInstanceLengthParameter(familyDocument, "L")
            : SizeTableTestDocuments.AddLengthParameter(familyDocument, "L");
        string headerName = instance ? "HeaderInstance" : "Header";
        SizeTableTestDocuments.SetFormula(
            familyDocument, result, $"size_lookup(\"{tableName}\", {headerName}, Width, Length)");
        return (tableName, header);
    }
}
