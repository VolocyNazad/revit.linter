using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Context.Abstractions.Services;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.ViewModels;
using Revit.Linter.FixReportProvider.Abstractions.Models;
using Revit.Linter.FixReportProvider.Abstractions.Services;
using Revit.Linter.Localization;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.OpenedDocuments.Abstractions.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;

namespace Revit.Linter.FixReportPresenter.ViewModels;

[GenerateLocalizedProperties]
internal sealed partial class FixReportViewModel : RevitInteractionViewModel
{
    private readonly IRevitContext _revitContext;
    private readonly IFixReportReceiver _fixReportReceiver;
    private readonly IEnumerable<IAccentElementsService> _accentElementsServices;
    private readonly IDocumentationLauncher _documentationLauncher;
    private readonly IUserInterfaceActivityStream _activityStream;
    private readonly ITableColumnsService _tableColumnsService;
    private readonly ITableStateService _tableState;
    private readonly SearchHistoryViewModel _searchHistory;
    private ReportRowAgeTicker? _rowAgeTicker;
    private bool _isRestoringView;
    private string? _lastActiveDocumentTitle;

    private static readonly Core.Abstractions.Models.DocumentationPage PanePage = new("Fix reports pane", "Панель результатов исправлений");

    public FixReportViewModel(
        IRevitContext revitContext, IRevitEventSource revitEventSource, IFixReportReceiver fixReportReceiver,
        IEnumerable<IAccentElementsService> accentElementsServices,
        IDocumentationLauncher documentationLauncher,
        IUserInterfaceActivityStream activityStream,
        IOpenedDocuments openedDocuments,
        ITableColumnsService tableColumnsService,
        ITableStateService tableState)
        : base(revitEventSource)
    {
        _documentationLauncher = documentationLauncher;
        _fixReportReceiver = fixReportReceiver;
        _revitContext = revitContext;
        _accentElementsServices = accentElementsServices;
        _activityStream = activityStream;
        _tableColumnsService = tableColumnsService;
        _tableState = tableState;
        _searchHistory = new(tableState, TableColumnIds.FixReport);
        Collection = [];
        OpenedDocuments = openedDocuments;
        AgeRefreshTime = DateTime.Now;
    }

    /// <summary>
    /// Gets the opened-document selector displayed by the view.
    /// </summary>
    public IOpenedDocuments OpenedDocuments { get; }

    /// <summary>Gets the moment the visible row ages are measured against.</summary>
    [ObservableProperty]
    public partial DateTime AgeRefreshTime { get; private set; }

    /// <summary>Opens the documentation of this pane; bound to F1 over the pane's help tooltips.</summary>
    [RelayCommand]
    private void OpenHelp() => _documentationLauncher.Open(PanePage);

    [ObservableProperty]
    public partial ObservableCollection<FixReportItemViewModel> Collection { get; private set; }
    partial void OnCollectionChanged(ObservableCollection<FixReportItemViewModel> value)
    {
        Rows.Attach(value);
        CollectionViewSource = Rows.ViewSource;
    }

    [ObservableProperty]
    public partial CollectionViewSource? CollectionViewSource { get; private set; }

    /// <summary>Gets the popup that hides and shows the data columns of the table.</summary>
    public TableColumnsViewModel Columns => field ??= new(
        TableColumnIds.FixReport,
        _tableColumnsService,
        [
            new(TableColumnKeys.Code, () => CodeHeader),
            new(TableColumnKeys.Message, () => MessageHeader),
            new(TableColumnKeys.Document, () => DocumentHeader),
            new(TableColumnKeys.Created, () => CreatedHeader),
        ]);

    [ObservableProperty]
    public partial FixReportItemViewModel? SelectedFixReport { get; set; }
    partial void OnSelectedFixReportChanged(FixReportItemViewModel? value)
    {
        if (value is not null)
            _activityStream.Publish(new Core.Abstractions.Models.FixSelectedActivity(value.Code));
    }

    [ObservableProperty]
    public partial string SearchField { get; set; } = string.Empty;
    partial void OnSearchFieldChanged(string value)
    {
        Rows.Refresh();
        SaveSearch(remember: true);
    }

    /// <summary>Gets the recent search texts of the fix report search box, newest first.</summary>
    public ObservableCollection<string> SearchHistory => _searchHistory.Items;

    /// <summary>Gets the switches that match the case and the whole words of the search text.</summary>
    public SearchOptionsViewModel SearchOptions => field ??= new(OnSearchOptionsChanged);

    private void OnSearchOptionsChanged()
    {
        Rows.Refresh();
        SaveSearch();
    }

    [ObservableProperty]
    public partial string? TargetDocumentTitle { get; set; }
    partial void OnTargetDocumentTitleChanged(string? value) => Rows.Refresh();

    #region [SelectElement] Command - Select element

    /// <summary> Select element </summary>
    [RelayCommand(CanExecute = nameof(CanSelectElement))]
    private void SelectElement(object? parameter)
    {
        if (parameter is ElementId element)
        {
            SelectElement(element);
            return;
        }
#if !AFTER2024
        if (parameter is not int elementId) return;
#else
        if (parameter is not long elementId) return;
#endif

        SelectElement(new(elementId));
    }
    private void SelectElement(ElementId elementId)
    {
        Document? targetdocument = _revitContext.ActiveDocument;
        if (targetdocument is null) return;

        _accentElementsServices.SelectElement(targetdocument, elementId);
    }
    private bool CanSelectElement(object? elementId)
#if !AFTER2024
        => elementId is int
#else
        => elementId is long or ElementId
#endif
        && _revitContext.ActiveDocument is { IsFamilyDocument: false };

    #endregion

    private FilteredRowCollection<FixReportItemViewModel> Rows => field ??=
        new(
            [new SortDescription(nameof(FixReportItemViewModel.CodeSortKey), ListSortDirection.Ascending)],
            IsRowVisible,
            tableId: TableColumnIds.FixReport,
            sortColumns:
            [
                new(TableColumnKeys.Code, nameof(FixReportItemViewModel.CodeSortKey)),
                new(TableColumnKeys.Message, nameof(FixReportItemViewModel.MessageText)),
                new(TableColumnKeys.Document, nameof(FixReportItemViewModel.DocumentTitle)),
                new(TableColumnKeys.Created, nameof(FixReportItemViewModel.Created)),
            ],
            tableState: _tableState);

    private bool IsRowVisible(FixReportItemViewModel viewModel)
    {
        Core.Abstractions.Models.SearchMatchOptions options = SearchOptions.ToMatchOptions();
        return (string.IsNullOrEmpty(TargetDocumentTitle) || string.Equals(TargetDocumentTitle, viewModel.DocumentTitle))
            && (Core.Abstractions.Models.SearchTextMatcher.Contains(viewModel.MessageText, SearchField, options)
            || Core.Abstractions.Models.SearchTextMatcher.Contains(viewModel.Code, SearchField, options));
    }

    private void SaveSearch(bool remember = false)
    {
        if (_isRestoringView) return;

        if (remember)
        {
            _tableState.ApplySearch(
                TableColumnIds.FixReport, SearchField, SearchOptions.MatchCase, SearchOptions.MatchWholeWord);
            _searchHistory.Refresh();
        }
        else
        {
            _tableState.SetSearch(
                TableColumnIds.FixReport, SearchField, SearchOptions.MatchCase, SearchOptions.MatchWholeWord);
        }
    }

    private void RestoreViewState()
    {
        TableSearchPreference? search = _tableState.GetSearch(TableColumnIds.FixReport);
        if (search is null) return;
        _searchHistory.Remember(search.Text);

        _isRestoringView = true;
        try
        {
            SearchOptions.MatchCase = search.MatchCase;
            SearchOptions.MatchWholeWord = search.MatchWholeWord;
            SearchField = search.Text;
        }
        finally
        {
            _isRestoringView = false;
        }
    }

    protected override void OnRevitChanged(RevitEventType revitEventType)
    {
        string? previousTitle = _lastActiveDocumentTitle;
        string? currentTitle = _revitContext.ActiveDocument?.Title;
        _lastActiveDocumentTitle = currentTitle;
        if (revitEventType is not RevitEventType.DocumentSaved) return;

        RenameRowsForSavedDocument(previousTitle, currentTitle);
    }

    private void RenameRowsForSavedDocument(string? oldTitle, string? newTitle)
    {
        if (oldTitle is null || newTitle is null) return;
        if (string.Equals(oldTitle, newTitle, StringComparison.Ordinal)) return;

        if (string.Equals(TargetDocumentTitle, oldTitle, StringComparison.Ordinal))
            TargetDocumentTitle = newTitle;

        bool renamed = false;
        foreach (FixReportItemViewModel row in Collection)
            renamed |= row.RenameDocument(oldTitle, newTitle);

        if (renamed) Rows.Refresh();
    }

    protected async override Task OnInitializing(CancellationToken cancellationToken = default)
    {
        await base.OnInitializing(cancellationToken);
        _lastActiveDocumentTitle = _revitContext.ActiveDocument?.Title;
        RestoreViewState();
        // The rows outlive the fix that created them, so their relative creation time is refreshed
        // while the pane is open instead of freezing at the moment each cell first appeared.
        _rowAgeTicker = new ReportRowAgeTicker(RefreshRowAges, Dispatcher.CurrentDispatcher);
        _fixReportReceiver.ReportSent += FixReportReceiver_FixReportSent;
    }
    protected async override Task OnDeinitializing(CancellationToken cancellationToken = default)
    {
        _rowAgeTicker?.Dispose();
        _rowAgeTicker = null;
        await base.OnDeinitializing(cancellationToken);
        _fixReportReceiver.ReportSent -= FixReportReceiver_FixReportSent;
    }

    private void RefreshRowAges() => AgeRefreshTime = DateTime.Now;

    private void FixReportReceiver_FixReportSent(object? sender, FixMessageSentEventArgs e)
    {
        var report = e.Report;
        FixReportItemViewModel item = new() {
            DocumentTitle = report.DocumentTitle,
            Created = report.Created,
            Code = report.Code,
            Template = report.Message.Format,
            Args = report.Message.Args.ToDictionary(i => i.Item1, i => i.Item2),
            AccentElementDelegate = i => SelectElement(i),
            ShowElementToolTipFormat = ShowElementToolTip,
            ExpandListToolTip = ExpandListToolTip,
        };
        Collection.Add(item);
    }
}
