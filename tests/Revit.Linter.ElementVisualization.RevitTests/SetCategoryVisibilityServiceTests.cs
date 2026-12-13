using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.ElementAccentor.Abstractions.Models;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using Revit.Linter.ElementAccentor.DI;
using static Revit.Linter.Testing.TestModelBuilder;

namespace Revit.Linter.ElementVisualization.RevitTests;

/// <summary>
/// Covers persistent category visibility through <c>ISetCategoryVisibilityService</c> in all four
/// modes: only the listed categories visible, only the listed ones hidden, and showing or hiding
/// only the listed ones. Restoring restores every category the operation changed.
/// </summary>
/// <remarks>
/// Runs inside live Revit like the other accentor tests; verify locally with the bridge.
/// </remarks>
public sealed class SetCategoryVisibilityServiceTests : ElementVisualizationTestBase
{
    [Test]
    public async Task Only_visible_shows_subcategories_of_a_listed_category()
    {
        Document document = _document!;
        View3D view = _view!;
        Category walls = document.Settings.Categories.get_Item(BuiltInCategory.OST_Walls);
        Category subcategory;
        using (Transaction transaction = new(document, "Create a subcategory"))
        {
            transaction.Start();
            subcategory = document.Settings.Categories.NewSubcategory(walls, "Test insulation");
            transaction.Commit();
        }

        ElementId insulationId = subcategory.Id;
        using (Transaction transaction = new(document, "Hide insulation"))
        {
            transaction.Start();
            view.SetCategoryHidden(insulationId, true);
            transaction.Commit();
        }

        using ServiceProvider services = CreateServices();
        ISetCategoryVisibilityService service = services.GetRequiredService<ISetCategoryVisibilityService>();
        using IRestoreSession session = service.Apply(
            document, view, [BuiltInCategory.OST_Walls], CategoryVisibilityMode.OnlyVisible);

        await Assert.That(view.GetCategoryHidden(insulationId)).IsFalse();

        session.Restore();
        await Assert.That(view.GetCategoryHidden(insulationId)).IsTrue();
    }

    [Test]
    public async Task Only_listed_categories_stay_visible()
    {
        using ServiceProvider services = CreateServices();
        ISetCategoryVisibilityService service = services.GetRequiredService<ISetCategoryVisibilityService>();

        using IRestoreSession session = service.Apply(
            _document!, _view!, [BuiltInCategory.OST_Walls], CategoryVisibilityMode.OnlyVisible);

        // Persistent visibility composes with the temporary mode instead of using it.
        await Assert.That(_view!.IsTemporaryHideIsolateActive()).IsFalse();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsFalse();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsFalse();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsFalse();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsFalse();
    }

    [Test]
    public async Task Show_mode_shows_the_listed_categories_and_leaves_the_rest_unchanged()
    {
        Document document = _document!;
        View3D view = _view!;
        HideBeforeTest(BuiltInCategory.OST_Walls, BuiltInCategory.OST_GenericModel);

        using ServiceProvider services = CreateServices();
        ISetCategoryVisibilityService service = services.GetRequiredService<ISetCategoryVisibilityService>();
        using IRestoreSession session = service.Apply(
            document, view, [BuiltInCategory.OST_Walls], CategoryVisibilityMode.Show);

        // The walls are shown, the generic models stay hidden.
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsFalse();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsTrue();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();
    }

    [Test]
    public async Task OnlyHidden_mode_hides_the_listed_categories_and_shows_the_rest()
    {
        Document document = _document!;
        View3D view = _view!;
        HideBeforeTest(BuiltInCategory.OST_GenericModel);

        using ServiceProvider services = CreateServices();
        ISetCategoryVisibilityService service = services.GetRequiredService<ISetCategoryVisibilityService>();
        using IRestoreSession session = service.Apply(
            document, view, [BuiltInCategory.OST_Walls], CategoryVisibilityMode.OnlyHidden);

        // The walls are hidden and the other hideable categories become visible.
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsTrue();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsFalse();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsFalse();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();
    }

    [Test]
    public async Task Listed_categories_are_hidden_and_unhidden_on_restore()
    {
        using ServiceProvider services = CreateServices();
        ISetCategoryVisibilityService service = services.GetRequiredService<ISetCategoryVisibilityService>();

        using IRestoreSession session = service.Apply(
            _document!, _view!, [BuiltInCategory.OST_GenericModel], CategoryVisibilityMode.Hide);

        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsFalse();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsFalse();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsFalse();
    }

    [Test]
    public async Task Hide_leaves_a_category_hidden_before_the_operation_hidden_after_restore()
    {
        Document document = _document!;
        View3D view = _view!;
        HideBeforeTest(BuiltInCategory.OST_GenericModel);

        using ServiceProvider services = CreateServices();
        ISetCategoryVisibilityService service = services.GetRequiredService<ISetCategoryVisibilityService>();
        using IRestoreSession session = service.Apply(
            document,
            view,
            [BuiltInCategory.OST_GenericModel, BuiltInCategory.OST_Walls],
            CategoryVisibilityMode.Hide);

        // The generic models were hidden already; only the walls change.
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsTrue();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsFalse();
    }

    [Test]
    public async Task A_listed_category_hidden_before_the_operation_is_shown_and_hidden_again_on_restore()
    {
        // The listed categories are the visible ones by definition of the step, so the operation also
        // shows a category the view was hiding before.
        Document document = _document!;
        View3D view = _view!;
        HideBeforeTest(BuiltInCategory.OST_Walls);

        using ServiceProvider services = CreateServices();
        ISetCategoryVisibilityService service = services.GetRequiredService<ISetCategoryVisibilityService>();
        using IRestoreSession session = service.Apply(
            document, view, [BuiltInCategory.OST_Walls], CategoryVisibilityMode.OnlyVisible);

        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsFalse();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsTrue();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsFalse();
    }

    [Test]
    public async Task Leaves_previously_hidden_categories_hidden_after_restore()
    {
        Document document = _document!;
        View3D view = _view!;
        HideBeforeTest(BuiltInCategory.OST_GenericModel);

        using ServiceProvider services = CreateServices();
        ISetCategoryVisibilityService service = services.GetRequiredService<ISetCategoryVisibilityService>();
        using IRestoreSession session = service.Apply(
            document, view, [BuiltInCategory.OST_Walls], CategoryVisibilityMode.OnlyVisible);

        // The generic models were already hidden, so there is nothing to change for them.
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_Walls)).IsFalse();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();

        session.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();
    }

    [Test]
    public async Task Works_while_temporary_isolate_is_active()
    {
        using ServiceProvider services = CreateServices();
        IAccentElementsService elementsService = services.GetServices<IAccentElementsService>()
            .Single(service => service.Type == AccentElementsType.IsolateElementsOnView);
        ISetCategoryVisibilityService categoriesService =
            services.GetRequiredService<ISetCategoryVisibilityService>();
        using IRestoreSession isolation = elementsService.Apply(_document!, _view!, [_wall!.Id]);

        using IRestoreSession visibility = categoriesService.Apply(
            _document!, _view!, [BuiltInCategory.OST_Walls], CategoryVisibilityMode.OnlyVisible);

        await Assert.That(_view!.IsTemporaryHideIsolateActive()).IsTrue();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsTrue();

        visibility.Restore();
        await Assert.That(GetCategoryHidden(BuiltInCategory.OST_GenericModel)).IsFalse();
        await Assert.That(_view.IsTemporaryHideIsolateActive()).IsTrue();
    }

    private protected override void CreateAdditionalElements()
    {
        CreateBox(_document!, 20, 0, 2, 2);
    }

    private void HideBeforeTest(params BuiltInCategory[] categories)
    {
        using Transaction transaction = new(_document!, "Hide categories before the test");
        transaction.Start();
        foreach (BuiltInCategory category in categories)
            _view!.SetCategoryHidden(GetCategoryId(category), true);
        transaction.Commit();
    }

    private ElementId GetCategoryId(BuiltInCategory category) =>
        Category.GetCategory(_document!, category)!.Id;

    private bool GetCategoryHidden(BuiltInCategory category) =>
        _view!.GetCategoryHidden(GetCategoryId(category));

    private static ServiceProvider CreateServices()
    {
        ServiceCollection services = new();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddElementAccentor();
        return services.BuildServiceProvider();
    }

}
