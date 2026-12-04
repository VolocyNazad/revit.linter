using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;

namespace Revit.Linter.ElementFixing.RevitTests;

public sealed class DeleteElementFixTests : ElementFixTestBase
{
    [Test]
    public async Task Execute_deletes_target_element()
    {
        DirectShape target = CreateDirectShape(CurrentDocument);
        ElementId targetId = target.Id;
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [DeleteStep()]);

        bool result = Execute(fix, target);

        await Assert.That(result).IsTrue();
        await Assert.That(CurrentDocument.GetElement(targetId)).IsNull();
    }

    [Test]
    public async Task Execute_deletes_explicit_target_and_dependency_sets()
    {
        Document document = CurrentDocument;
        DirectShape target = CreateDirectShape(document);
        DirectShape dependency = CreateDirectShape(document);
        ElementId targetId = target.Id;
        ElementId dependencyId = dependency.Id;
        using ServiceProvider provider = CreateProvider();
        IElementFix fix = CreateFix(provider, [
            DeleteStep(ElementVisualizationSetKeys.Target, ElementVisualizationSetKeys.Dependencies),
        ]);

        bool result = Execute(fix, target, dependency);

        await Assert.That(result).IsTrue();
        await Assert.That(document.GetElement(targetId)).IsNull();
        await Assert.That(document.GetElement(dependencyId)).IsNull();
    }

    private static DirectShape CreateDirectShape(Document document)
    {
        using Transaction transaction = new(document, "Create test element");
        transaction.Start();
        ElementId categoryId = Category.GetCategory(document, BuiltInCategory.OST_GenericModel).Id;
        DirectShape element = DirectShape.CreateElement(document, categoryId);
        transaction.Commit();
        return element;
    }
}
