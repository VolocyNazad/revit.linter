using CommunityToolkit.Mvvm.ComponentModel;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using System.Windows.Threading;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>
/// Shared state of a diagnostic or fix report pane: the selected document filter, the row age clock
/// and the rename of rows whose document was saved under another name.
/// </summary>
/// <typeparam name="TRow">The row type the table displays.</typeparam>
/// <remarks>
/// Both report panes show rows with a document title and a relative creation age. This type keeps the
/// age ticker and the saved-document rename in one place; a derived pane supplies its row collection
/// and refresh operation.
/// </remarks>
public abstract partial class ReportPaneViewModel<TRow> : SearchPaneViewModel
    where TRow : ReportRowViewModel
{
    private ReportRowAgeTicker? _rowAgeTicker;
    private bool _isRenamingDocument;

    /// <summary>Initializes the shared report pane state.</summary>
    /// <param name="revitEventSource">Publishes the Revit application events the pane observes.</param>
    /// <param name="tableState">Remembers the search and the history between sessions.</param>
    /// <param name="tableId">The table identifier, one of <see cref="TableColumnIds"/>.</param>
    protected ReportPaneViewModel(
        IRevitEventSource revitEventSource,
        ITableStateService tableState,
        string tableId) : base(revitEventSource, tableState, tableId)
        => AgeRefreshTime = DateTime.Now;

    /// <summary>Gets the moment the visible row ages are measured against.</summary>
    [ObservableProperty]
    public partial DateTime AgeRefreshTime { get; private set; }

    /// <summary>Gets or sets the document the table is filtered to; a blank title shows every document.</summary>
    [ObservableProperty]
    public partial string? TargetDocumentTitle { get; set; }

    partial void OnTargetDocumentTitleChanged(string? value)
    {
        if (!_isRenamingDocument) RefreshRows();
    }

    /// <summary>Gets or sets the title the active document had at the previous Revit event.</summary>
    protected string? LastActiveDocumentTitle { get; set; }

    /// <summary>Refreshes the table rows after the document filter or a row property changed.</summary>
    protected abstract void RefreshRows();

    /// <summary>Starts refreshing the relative age of the rows while the pane is open.</summary>
    protected void StartRowAgeTicker()
        => _rowAgeTicker = new ReportRowAgeTicker(RefreshRowAges, Dispatcher.CurrentDispatcher);

    /// <summary>Stops refreshing the relative age of the rows.</summary>
    protected void StopRowAgeTicker()
    {
        _rowAgeTicker?.Dispose();
        _rowAgeTicker = null;
    }

    /// <summary>
    /// Renames the rows of a document that was saved under another title and updates the document
    /// filter when it selected the old title.
    /// </summary>
    /// <param name="oldTitle">The title the document had before the save.</param>
    /// <param name="newTitle">The title the document has after the save.</param>
    /// <param name="rows">The rows displayed by the pane.</param>
    /// <returns><see langword="true"/> when at least one row was renamed.</returns>
    protected bool RenameRowsForSavedDocument(string? oldTitle, string? newTitle, IEnumerable<TRow> rows)
    {
        if (oldTitle is null || newTitle is null) return false;
        if (string.Equals(oldTitle, newTitle, StringComparison.Ordinal)) return false;

        bool targetChanged = string.Equals(TargetDocumentTitle, oldTitle, StringComparison.Ordinal);
        bool renamed = false;
        foreach (TRow row in rows)
            renamed |= row.RenameDocument(oldTitle, newTitle);

        if (targetChanged)
        {
            _isRenamingDocument = true;
            try
            {
                TargetDocumentTitle = newTitle;
            }
            finally
            {
                _isRenamingDocument = false;
            }
        }

        OnDocumentRenamed(oldTitle, newTitle, renamed);
        if (targetChanged || renamed) RefreshRows();
        return renamed;
    }

    /// <summary>Notifies a derived pane that a saved document was renamed.</summary>
    /// <param name="oldTitle">The title the document had before the save.</param>
    /// <param name="newTitle">The title the document has after the save.</param>
    /// <param name="renamed">Whether at least one row was renamed.</param>
    protected virtual void OnDocumentRenamed(string oldTitle, string newTitle, bool renamed)
    {
    }

    private void RefreshRowAges() => AgeRefreshTime = DateTime.Now;
}
