using Autodesk.Revit.DB.Events;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Diagnostic.RevitTests;

/// <summary>
/// Covers the document title after a save under another name and the row rename that keeps the findings
/// of that document in the report panes.
/// </summary>
public sealed class SaveAsTitleTests : ProjectDocumentTestBase
{
    [Test]
    public async Task Save_as_changes_the_document_title_to_the_new_file_name()
    {
        Document document = _document!;
        string path = Path.Combine(Path.GetTempPath(), $"RevitLinterSaveAs{Guid.NewGuid():N}.rvt");
        bool savedAsRaised = false;

        void OnSavedAs(object? sender, DocumentSavedAsEventArgs e) => savedAsRaised = true;

        Application.DocumentSavedAs += OnSavedAs;
        try
        {
            document.SaveAs(path);

            await Assert.That(savedAsRaised).IsTrue();
            await Assert.That(document.Title).IsEqualTo(Path.GetFileNameWithoutExtension(path));
        }
        finally
        {
            Application.DocumentSavedAs -= OnSavedAs;
            document.Close(false);
            _document = null;
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Test]
    public async Task RenameDocument_changes_only_the_row_of_the_old_title()
    {
        ReportRowViewModel row = new TestRow
        {
            Code = "SHRD001",
            DocumentTitle = "Old name",
            Template = "{elementId}",
            Args = [],
            AccentElementDelegate = _ => { },
            Created = DateTime.Now,
            ShowElementToolTipFormat = "{0}",
            ExpandListToolTip = "{0}",
        };

        await Assert.That(row.RenameDocument("Old name", "New name")).IsTrue();
        await Assert.That(row.DocumentTitle).IsEqualTo("New name");
        await Assert.That(row.RenameDocument("Another name", "New name")).IsFalse();
    }

    private sealed class TestRow : ReportRowViewModel;
}
