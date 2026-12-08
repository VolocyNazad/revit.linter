using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.ElementVisualization.Services;

namespace Revit.Linter.ElementVisualization.RevitTests;

/// <summary>
/// Covers the view settings a project can lock before the visualization view exists. Revit rejects a
/// detail-level assignment through <see cref="View.DetailLevel"/> when a view template controls it,
/// and that refusal used to reach the WPF dispatcher and close the whole Revit session.
/// </summary>
public sealed class VisualizationViewServiceTests : ProjectDocumentTestBase
{
    [Test]
    public async Task A_default_template_of_the_view_type_does_not_block_the_visualization_view()
    {
        Document document = _document!;
        ViewFamilyType viewFamilyType = FindThreeDimensionalViewFamilyType(document);
        ElementId templateId = CreateLockingTemplate(document, viewFamilyType);
        await Assert.That(viewFamilyType.DefaultTemplateId.Equals(templateId)).IsTrue();

        View3D probe = CreateThreeDimensionalView(document, viewFamilyType.Id);
        await Assert.That(probe.CanModifyDetailLevel()).IsFalse();

        View3D view = CreateService().GetOrCreateView(document);

        await Assert.That(view.ViewTemplateId.Equals(ElementId.InvalidElementId)).IsTrue();
        await Assert.That(view.DetailLevel).IsEqualTo(ViewDetailLevel.Fine);
        await Assert.That(view.DisplayStyle).IsEqualTo(DisplayStyle.Shading);
    }

    [Test]
    public async Task An_existing_visualization_view_keeps_its_locked_template_and_is_reused()
    {
        Document document = _document!;
        VisualizationViewService service = CreateService();
        View3D view = service.GetOrCreateView(document);
        ViewFamilyType viewFamilyType = FindThreeDimensionalViewFamilyType(document);
        ElementId templateId = CreateLockingTemplate(document, viewFamilyType);

        using (var transaction = new Transaction(document, "Assign the locked template"))
        {
            transaction.Start();
            view.ViewTemplateId = templateId;
            transaction.Commit();
        }

        await Assert.That(view.DetailLevel).IsEqualTo(ViewDetailLevel.Medium);

        View3D reused = service.GetOrCreateView(document);

        await Assert.That(reused.Id.Equals(view.Id)).IsTrue();
        await Assert.That(reused.ViewTemplateId.Equals(templateId)).IsTrue();
        await Assert.That(reused.DetailLevel).IsEqualTo(ViewDetailLevel.Medium);
    }

    private static VisualizationViewService CreateService() =>
        new(NullLogger<VisualizationViewService>.Instance);

    private static ViewFamilyType FindThreeDimensionalViewFamilyType(Document document) =>
        new FilteredElementCollector(document)
            .OfClass(typeof(ViewFamilyType))
            .Cast<ViewFamilyType>()
            .First(type => type.ViewFamily == ViewFamily.ThreeDimensional);

    // A template controls the detail level unless the parameter is listed as non-controlled. The
    // Medium value makes the refusal observable in a view that inherits the template.
    private static ElementId CreateLockingTemplate(Document document, ViewFamilyType viewFamilyType)
    {
        using var transaction = new Transaction(document, "Create a 3D template that locks the detail level");
        transaction.Start();
        View3D source = View3D.CreateIsometric(document, viewFamilyType.Id);
        View template = source.CreateViewTemplate();
        List<ElementId> nonControlled = template.GetNonControlledTemplateParameterIds().ToList();
        nonControlled.Remove(new ElementId(BuiltInParameter.VIEW_DETAIL_LEVEL));
        template.SetNonControlledTemplateParameterIds(nonControlled);
        template.DetailLevel = ViewDetailLevel.Medium;
        viewFamilyType.DefaultTemplateId = template.Id;
        transaction.Commit();
        return template.Id;
    }

    private static View3D CreateThreeDimensionalView(Document document, ElementId viewFamilyTypeId)
    {
        using var transaction = new Transaction(document, "Create a 3D view");
        transaction.Start();
        View3D view = View3D.CreateIsometric(document, viewFamilyTypeId);
        transaction.Commit();
        return view;
    }
}
