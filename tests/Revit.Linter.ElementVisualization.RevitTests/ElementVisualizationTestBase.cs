namespace Revit.Linter.ElementVisualization.RevitTests;

/// <summary>
/// Shared fixture for the element visualization tests: a project document with a wall and a 3D view.
/// </summary>
public abstract class ElementVisualizationTestBase : RevitApiTest
{
    private protected Document? _document;
    private protected Wall? _wall;
    private protected View3D? _view;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateDocument()
    {
        _document = Application.NewProjectDocument(UnitSystem.Metric);
        using Transaction transaction = new(_document, "Create visualization test scene");
        transaction.Start();
        Level level = Level.Create(_document, 0);
        _wall = Wall.Create(
            _document,
            Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0)),
            level.Id,
            false);
        CreateAdditionalElements();
        ViewFamilyType viewFamilyType = new FilteredElementCollector(_document)
            .OfClass(typeof(ViewFamilyType))
            .Cast<ViewFamilyType>()
            .First(type => type.ViewFamily == ViewFamily.ThreeDimensional);
        _view = View3D.CreateIsometric(_document, viewFamilyType.Id);
        transaction.Commit();
    }

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseDocument()
    {
        _view?.Dispose();
        _document?.Close(false);
    }

    /// <summary>Adds the elements a derived test needs on top of the wall.</summary>
    private protected virtual void CreateAdditionalElements()
    {
    }
}
