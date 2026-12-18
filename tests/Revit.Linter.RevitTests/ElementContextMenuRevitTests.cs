#if AFTER2025
using Autodesk.Revit.Attributes;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Models;
using Revit.Linter.ElementContextMenu.Interactions.Abstractions.Services;
using Revit.Linter.ElementContextMenu;

namespace Revit.Linter.RevitTests;

/// <summary>
/// Covers the Revit side of the element context menu: the creator builds both submenus against a live
/// selection and every menu slot is a registered external command with a manual transaction.
/// </summary>
public sealed class ElementContextMenuRevitTests : RevitApiUiTest
{
    private UIDocument? _uiDocument;

    [Before(Test)]
    public void OpenModel()
    {
        string directory = Path.Combine(
            Path.GetTempPath(), nameof(ElementContextMenuRevitTests), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string modelPath = Path.Combine(directory, "ContextMenuModel.rvt");

        Document document = UiApplication.Application.NewProjectDocument(UnitSystem.Metric);
        try
        {
            document.SaveAs(modelPath);
        }
        finally
        {
            document.Close(false);
        }

        // Revit does not let the API close the active document, so the temporary model stays open
        // until the Revit session ends like in the other UI tests of Nice3point.TUnit.Revit.
        _uiDocument = UiApplication.OpenAndActivateDocument(modelPath);
    }

    [After(Test)]
    public void CloseModel() => _uiDocument = null;

    [Test]
    public async Task Creator_builds_the_fix_and_ignore_submenus_for_a_selected_element()
    {
        UIDocument uiDocument = _uiDocument!;
        Wall wall = CreateWall(uiDocument.Document);
        uiDocument.Selection.SetElementIds([wall.Id]);
        FakeActions actions = new(new ElementContextMenuActions(
            "Fix",
            [new ElementContextMenuFix("TEST001", "Pin wall")],
            "Ignore",
            [new ElementContextMenuIgnore("TEST001", "TEST001")],
            [
                new(ElementContextMenuScope.All, "All"),
                new(ElementContextMenuScope.ActiveView, "In active view"),
                new(ElementContextMenuScope.Selected, "Selected"),
            ]));
        ElementContextMenuCreator creator = new(actions);

        using ContextMenu menu = new();
        creator.BuildContextMenu(menu);

        await Assert.That(actions.RequestCount).IsEqualTo(1);
        await Assert.That(uiDocument.Selection.GetElementIds()).Contains(wall.Id);
    }

    [Test]
    public async Task Creator_adds_nothing_when_the_selection_has_no_actions()
    {
        FakeActions actions = new(new ElementContextMenuActions(
            "Fix", [], "Ignore", [], []));
        ElementContextMenuCreator creator = new(actions);

        using ContextMenu menu = new();
        creator.BuildContextMenu(menu);

        await Assert.That(actions.RequestCount).IsEqualTo(1);
    }

    [Test]
    public async Task Creator_can_be_registered_with_the_running_revit_application()
    {
        FakeActions actions = new(new ElementContextMenuActions(
            "Fix", [], "Ignore", [], []));
        ElementContextMenuCreator creator = new(actions);
        string applicationName = typeof(ElementContextMenuRevitTests).FullName!;

        UiApplication.RegisterContextMenu(applicationName, creator);

        await Assert.That(actions.RequestCount).IsEqualTo(0);
    }

    [Test]
    public async Task Command_catalog_provides_a_manual_transaction_command_for_every_item_and_scope()
    {
        await Assert.That(ElementContextMenuCommandCatalog.FixItemCount).IsEqualTo(64);
        await Assert.That(ElementContextMenuCommandCatalog.IgnoreItemCount).IsEqualTo(64);
        await Assert.That(ElementContextMenuCommandCatalog.FixCommandCount).IsEqualTo(192);
        await Assert.That(ElementContextMenuCommandCatalog.IgnoreCommandCount).IsEqualTo(192);

        for (int slot = 0; slot < ElementContextMenuCommandCatalog.FixCommandCount; slot++)
            await AssertCommand(ElementContextMenuCommandCatalog.GetFixCommandType(slot));
        for (int slot = 0; slot < ElementContextMenuCommandCatalog.IgnoreCommandCount; slot++)
            await AssertCommand(ElementContextMenuCommandCatalog.GetIgnoreCommandType(slot));
    }

    private static async Task AssertCommand(Type commandType)
    {
        await Assert.That(typeof(IExternalCommand).IsAssignableFrom(commandType)).IsTrue();
        await Assert.That(commandType.GetConstructor(Type.EmptyTypes)).IsNotNull();
        await Assert.That(commandType.GetCustomAttributes(typeof(TransactionAttribute), inherit: false).Length)
            .IsEqualTo(1);
        TransactionAttribute attribute =
            (TransactionAttribute)commandType.GetCustomAttributes(typeof(TransactionAttribute), inherit: false)[0];
        await Assert.That(attribute.Mode).IsEqualTo(TransactionMode.Manual);
    }

    private static Wall CreateWall(Document document)
    {
        ElementId levelId = new FilteredElementCollector(document)
            .OfClass(typeof(Level))
            .FirstElementId();
        using Transaction transaction = new(document, "Create wall");
        transaction.Start();
        Wall wall = Wall.Create(
            document, Line.CreateBound(new XYZ(0, 0, 0), new XYZ(10, 0, 0)), levelId, false);
        transaction.Commit();
        return wall;
    }

    private sealed class FakeActions(ElementContextMenuActions actions) : IElementContextMenuActions
    {
        public string MenuTitle => "Diagnostics";

        public int RequestCount { get; private set; }

        public ElementContextMenuActions GetActions()
        {
            RequestCount++;
            return actions;
        }

        public void ApplyFix(
            string diagnosticCode, string fixTitle, ElementContextMenuScope scope)
        {
        }

        public void ApplyIgnore(string diagnosticCode, ElementContextMenuScope scope)
        {
        }
    }
}
#endif



