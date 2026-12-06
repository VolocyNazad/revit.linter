using Revit.Linter.ElementDiagnostics.Diagnostics.GroupExists;
using Revit.Linter.ElementDiagnostics.Diagnostics.GroupNested;
using static Revit.Linter.Testing.TestModelBuilder;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class GroupFixTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Ungroup_dissolves_group_and_keeps_members()
    {
        Document document = _document!;
        Group group = CreateGroup(document);
        ElementId groupId = group.Id;
        var fix = new UngroupGroup();

        bool result;
        using (Transaction transaction = new(document, "Ungroup test group"))
        {
            transaction.Start();
            result = fix.Execute(group);
            transaction.Commit();
        }

        await Assert.That(fix.Identity.Code).IsEqualTo("SHRD0027");
        await Assert.That(result).IsTrue();
        await Assert.That(document.GetElement(groupId)).IsNull();
        await Assert.That(CountGroups(document)).IsEqualTo(0);
        await Assert.That(CountMembers(document)).IsEqualTo(2);
    }

    [Test]
    public async Task Ungroup_nested_group_dissolves_inner_group()
    {
        Document document = _document!;
        Group inner = CreateGroup(document);
        Group outer = CreateOuterGroup(document, inner);
        inner = (Group)document.GetElement(inner.Id)
            ?? throw new InvalidOperationException("The test inner group was not found.");
        ElementId innerId = inner.Id;
        ElementId outerId = outer.Id;
        var fix = new UngroupNestedGroup();

        await Assert.That(inner.GroupId).IsNotEqualTo(ElementId.InvalidElementId);

        bool result;
        using (Transaction transaction = new(document, "Ungroup test nested group"))
        {
            transaction.Start();
            result = fix.Execute(inner);
            transaction.Commit();
        }

        await Assert.That(fix.Identity.Code).IsEqualTo("SHRD0021");
        await Assert.That(result).IsTrue();
        await Assert.That(document.GetElement(innerId)).IsNull();
        await Assert.That(document.GetElement(outerId)).IsNotNull();
        await Assert.That(CountGroups(document)).IsEqualTo(1);
    }

    [Test]
    public async Task Non_group_element_is_rejected()
    {
        Document document = _document!;
        DirectShape target;
        using (Transaction transaction = new(document, "Create test element"))
        {
            transaction.Start();
            ElementId categoryId = Category.GetCategory(document, BuiltInCategory.OST_GenericModel).Id;
            target = DirectShape.CreateElement(document, categoryId);
            transaction.Commit();
        }
        var fix = new UngroupGroup();

        bool result;
        using (Transaction transaction = new(document, "Ungroup test element"))
        {
            transaction.Start();
            result = fix.Execute(target);
            transaction.Commit();
        }

        await Assert.That(result).IsFalse();
    }

    private static int CountGroups(Document document) =>
        new FilteredElementCollector(document).OfClass(typeof(Group)).GetElementCount();

    private static int CountMembers(Document document) =>
        new FilteredElementCollector(document).OfClass(typeof(DirectShape)).GetElementCount();
}
