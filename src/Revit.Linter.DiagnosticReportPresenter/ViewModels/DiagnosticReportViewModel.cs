using Revit.Linter.Localization;
using Autodesk.Revit.DB.Events;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.DiagnosticReportPresenter.Interactions.Abstractions.Services;
using Revit.Linter.DiagnosticReportPresenter.Infrastructure;
using Revit.Linter.DiagnosticReportPresenter.Services;
using Revit.Linter.OpenedDocuments.Abstractions.Services;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.ViewModels;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Services;
using Revit.Linter.ElementAccentor.Abstractions.Services;
using Revit.Linter.ElementChangesProvider.Abstractions.Models;
using Revit.Linter.ElementChangesProvider.Abstractions.Services;
using Revit.Linter.ElementIgnoring.Abstractions.Models;
using Revit.Linter.ElementIgnoring.Abstractions.Services;
using Revit.Linter.FixReportProvider.Abstractions.Services;
using IDotUnderstand;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Threading;
using Toolkit.ValueStore.Abstractions;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportPresenter.ViewModels;

// Feature-specific members live in partial files next to this one: .Navigation.cs for stepping through
// findings, .Commands.cs for clipboard and export, .Visualization.cs for pipelines and .Fixes.cs for fixes.
internal sealed partial class DiagnosticReportViewModel : IDiagnosticReportPresenter
{
    public void Clear()
    {
        RestoreActiveVisualizationOrSchedule();
        RestoreHeatmapOrSchedule();
        Collection.Clear();
        RefreshFilters();
    }

    public void Clear(string documentTitle)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        // The selector can still hold the title it read before a save under another name. Refreshing it
        // here keeps the document filter and the title of the run on the same value.
        OpenedDocuments.Refresh();
        // A saved title can change without a model change, for example when a detached model is saved
        // under another name. The document of the run becomes the displayed one here, instead of
        // waiting for the next Revit event to update the selector and hide the new rows.
        TargetDocumentTitle = documentTitle;
        if (_activeVisualizationDocument is { IsValidObject: true } activeDocument
            && string.Equals(activeDocument.Title, documentTitle, StringComparison.Ordinal))
            RestoreActiveVisualizationOrSchedule();
        RestoreHeatmapOrSchedule();
        List<DiagnosticReportItemViewModel> remaining =
            Collection.Where(i => i.DocumentTitle != documentTitle).ToList();
        int removedCount = Collection.Count - remaining.Count;

        // Removing items one by one makes the sorted collection view search for and handle every item
        // separately, which takes quadratic time on a large report. The items are dropped in one
        // operation instead: a reset when nothing remains, a new collection when other documents' items do.
        if (remaining.Count == 0)
            Collection.Clear();
        else if (removedCount > 0)
            Collection = new BatchObservableCollection<DiagnosticReportItemViewModel>(remaining);

        RefreshFilters();
        _logger.LogDebug(
            "Cleared {ReportCount} diagnostic reports of {DocumentTitle} in {ElapsedMilliseconds} ms",
            removedCount, documentTitle, stopwatch.ElapsedMilliseconds);
    }


    /// <inheritdoc />
    public void ClearFindings(string diagnosticCode)
    {
        if (string.IsNullOrWhiteSpace(diagnosticCode))
            throw new ArgumentException("The diagnostic code is required.", nameof(diagnosticCode));

        RestoreHeatmapOrSchedule();
        List<DiagnosticReportItemViewModel> remaining = Collection
            .Where(item => !string.Equals(item.Code, diagnosticCode, StringComparison.Ordinal))
            .ToList();
        int removedCount = Collection.Count - remaining.Count;
        if (removedCount == 0) return;

        if (string.Equals(_activeVisualizationPipeline?.Identity.Code, diagnosticCode, StringComparison.Ordinal)
            && _activeVisualizationDocument is { IsValidObject: true } activeDocument
            && activeDocument.Equals(_revitContext.ActiveDocument))
            RestoreActiveVisualizationOrSchedule();

        // Removing items one by one makes the sorted collection view handle every item separately, which
        // takes quadratic time on a large report; the rows are dropped in one operation instead.
        if (remaining.Count == 0)
            Collection.Clear();
        else
            Collection = new BatchObservableCollection<DiagnosticReportItemViewModel>(remaining);

        RefreshFilters();
        _logger.LogInformation(
            "Cleared {ReportCount} findings of diagnostic {DiagnosticCode}", removedCount, diagnosticCode);
    }

    public int Refresh(string documentTitle)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        if (_batchRowCount > 0)
        {
            double ticksPerMillisecond = System.Diagnostics.Stopwatch.Frequency / 1000.0;
            _logger.LogDebug(
                "Diagnostic report rows received in batches: {RowCount}; creating the rows took {CreationMilliseconds:F0} ms, adding them to the list took {AdditionMilliseconds:F0} ms",
                _batchRowCount, _batchCreationTicks / ticksPerMillisecond, _batchAdditionTicks / ticksPerMillisecond);
            _batchRowCount = 0;
            _batchCreationTicks = 0;
            _batchAdditionTicks = 0;
        }

        RefreshFilters();
        _logger.LogDebug(
            "Refreshed the diagnostic report view with {ReportCount} reports in {ElapsedMilliseconds} ms",
            Collection.Count, stopwatch.ElapsedMilliseconds);
        return Collection.Count(item => string.Equals(item.DocumentTitle, documentTitle, StringComparison.Ordinal));
    }

    /// <inheritdoc />
    public void SetDocumentChangesRefresh(bool isEnabled)
    {
        if (_documentChangesRefreshEnabled == isEnabled) return;

        _documentChangesRefreshEnabled = isEnabled;
        _refreshScheduler.SetPaused(!isEnabled);

        _logger.LogDebug(
            "Diagnostic report updates on document changes are {State}",
            isEnabled ? "enabled" : "paused");
    }
}

[GenerateLocalizedProperties]
internal sealed partial class DiagnosticReportViewModel : ReportPaneViewModel<DiagnosticReportItemViewModel>, IDisposable
{
    private readonly IRevitUiContext _revitContext;
    private readonly IRevitEventSource _revitEventSource;
    private readonly IRevitDocumentChangeSource _revitDocumentChangeSource;
    private readonly IFixReportSender _fixReportSender;
    private readonly IEnumerable<IAccentElementsService> _accentElementsServices;
    private readonly IDiagnosticReportReceiver _diagnosticReportReceiver;
    private readonly IElementChangesReceiver _elementChangesReceiver;
    private readonly IDiagnosticCatalog _diagnosticCatalog;
    private readonly IDiagnosticService _diagnosticService;
    private readonly IIgnoreElementProvider _ignoreElementProvider;
    private readonly IIgnoreListManager _ignoreListManager;
    private readonly IDialog _dialog;
    private readonly IChoiceDialog _choiceDialog;
    private readonly IDocumentationLauncher _documentationLauncher;
    private readonly IUserInterfaceActivityStream _activityStream;
    private readonly IVisualizationViewProvider _visualizationViewProvider;
    private readonly IVisualizationViewReference _visualizationViewReference;
    private readonly IElementHeatmapService _heatmapService;
    private readonly ILogger<DiagnosticReportViewModel> _logger;
    private readonly IApplicationEnvironment _applicationEnvironment;
    private readonly IConfirmationDialog _confirmationDialog;
    private readonly IDiagnosticReportExportService _exportService;
    private readonly IClipboardService _clipboardService;
    private readonly IShellLauncher _shellLauncher;
    private readonly IValueStore<ReportExportSettings> _reportExportSettings;
    private readonly IRevitIdlingScheduler _idlingScheduler;
    private readonly ITableColumnsService _tableColumnsService;
    private readonly ITableStateService _tableState;
    private readonly IAlertService _alertService;
    private readonly AlertQueueViewModel _alertQueue;
    private readonly IDiagnosticRefreshScheduler _refreshScheduler;
    private readonly IDiagnosticStateEditor _diagnosticStateEditor;
    private readonly INewDiagnosticOffer _newDiagnosticOffer;
    private DiagnosticSearchQuery? _searchQuery;
    private IDiagnosticCatalogSnapshotLease? _catalogLease;
    // Tags and registrations are looked up per report row; code-keyed indexes keep row creation O(1)
    // on large reports.
    private readonly Dictionary<string, IReadOnlyList<string>> _tagsByCode = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ElementDiagnosticRegistration> _elementRegistrationsByCode =
        new(StringComparer.Ordinal);
    private readonly Dictionary<string, DocumentDiagnosticRegistration> _documentRegistrationsByCode =
        new(StringComparer.Ordinal);
    private IElementVisualizationPipeline? _activeVisualizationPipeline;
    private ElementId? _activeVisualizationTargetId;
    private Document? _activeVisualizationDocument;
    private ElementId? _activeVisualizationViewId;
    private bool _activeVisualizationReferenceEnabled;
    private string? _activeVisualizationCode;
    private string? _activeVisualizationTitle;
    private bool _catalogChangesEnabled;
    private bool _isResettingFilters;
    private Dispatcher? _dispatcher;
    private readonly object _restoreScheduleSync = new();
    private Task? _scheduledRestore;

    private bool _documentChangesRefreshEnabled = true;

    public DiagnosticReportViewModel(
            IRevitUiContext revitContext, IRevitIdlingScheduler idlingScheduler, IRevitEventSource revitEventSource,
            IRevitDocumentChangeSource revitDocumentChangeSource,
            IEnumerable<IAccentElementsService> accentElementsServices,
            IFixReportSender fixReportSender,
            IDiagnosticReportReceiver diagnosticReportReceiver, IElementChangesReceiver elementChangesReceiver,
            IDiagnosticCatalog diagnosticCatalog,
            IDiagnosticService diagnosticService, IIgnoreElementProvider ignoreElementProvider,
            IIgnoreListManager ignoreListManager,
            IDialog dialog, IAlertService alertService, IConfirmationDialog confirmationDialog, IChoiceDialog choiceDialog,
            IDocumentationLauncher documentationLauncher,
            IUserInterfaceActivityStream activityStream,
            IVisualizationViewProvider visualizationViewProvider,
            IVisualizationViewReference visualizationViewReference,
            IElementHeatmapService heatmapService,
            IDiagnosticReportExportService exportService, IClipboardService clipboardService,
            IShellLauncher shellLauncher, IValueStore<ReportExportSettings> reportExportSettings,
            IApplicationEnvironment applicationEnvironment,
            IOpenedDocuments openedDocuments,
            ITableColumnsService tableColumnsService,
            ITableStateService tableState,
            IDiagnosticRefreshScheduler refreshScheduler,
            IDiagnosticStateEditor diagnosticStateEditor,
            INewDiagnosticOffer newDiagnosticOffer,
            ILogger<DiagnosticReportViewModel> logger)
        : base(revitEventSource, tableState, TableColumnIds.DiagnosticReport)
    {
        _accentElementsServices = accentElementsServices;
        _diagnosticReportReceiver = diagnosticReportReceiver;
        _elementChangesReceiver = elementChangesReceiver;
        _revitContext = revitContext;
        _revitEventSource = revitEventSource;
        _revitDocumentChangeSource = revitDocumentChangeSource;
        _idlingScheduler = idlingScheduler;
        _fixReportSender = fixReportSender;
        _diagnosticCatalog = diagnosticCatalog;
        _diagnosticService = diagnosticService;
        _ignoreElementProvider = ignoreElementProvider;
        _ignoreListManager = ignoreListManager;
        _dialog = dialog;
        _choiceDialog = choiceDialog;
        _documentationLauncher = documentationLauncher;
        _activityStream = activityStream;
        _visualizationViewProvider = visualizationViewProvider;
        _visualizationViewReference = visualizationViewReference;
        _heatmapService = heatmapService;
        _logger = logger;
        _confirmationDialog = confirmationDialog;
        _exportService = exportService;
        _clipboardService = clipboardService;
        _shellLauncher = shellLauncher;
        _applicationEnvironment = applicationEnvironment;
        _reportExportSettings = reportExportSettings;
        _tableColumnsService = tableColumnsService;
        _tableState = tableState;
        _alertService = alertService;
        _alertQueue = new AlertQueueViewModel(alertService, AlertPlacement.DiagnosticReport);
        _refreshScheduler = refreshScheduler;
        _diagnosticStateEditor = diagnosticStateEditor;
        _newDiagnosticOffer = newDiagnosticOffer;
        OpenedDocuments = openedDocuments;

        Collection = new BatchObservableCollection<DiagnosticReportItemViewModel>();
    }

    /// <summary>
    /// Gets the opened-document selector displayed by the view.
    /// </summary>
    public IOpenedDocuments OpenedDocuments { get; }

    [ObservableProperty]
    public partial ObservableCollection<DiagnosticReportItemViewModel> Collection { get; private set; }
    partial void OnCollectionChanged(ObservableCollection<DiagnosticReportItemViewModel> value)
    {
        Rows.Attach(value);
        CollectionViewSource = Rows.ViewSource;
        // The filters are rebuilt from the rows, so an empty report still offers its severity and state
        // filters. The rows of a run must match an existing filter group from the moment they arrive,
        // not only after the run finishes and Refresh rebuilds the groups.
        RefreshFilters();
    }

    [ObservableProperty]
    public partial CollectionViewSource? CollectionViewSource { get; private set; }

    /// <summary>Gets the inline alert shown now; the remaining alerts wait in the alert service.</summary>
    public AlertViewModel? CurrentAlert => _alertQueue.CurrentAlert;

    /// <summary>Gets whether the pane has an inline alert to show.</summary>
    public bool HasAlerts => _alertQueue.HasAlerts;

    /// <summary>Gets the report rows currently selected in the table.</summary>
    /// <remarks>The selection behavior of the table keeps this list in step with the grid.</remarks>
    public ObservableCollection<DiagnosticReportItemViewModel> SelectedReports { get; } = [];

    private TableColumnsViewModel? _columns;

    /// <summary>Gets the popup that hides and shows the data columns of the table.</summary>
    /// <remarks>The action columns have no key, so they are not listed and always stay visible.</remarks>
    public TableColumnsViewModel Columns => _columns ??= new(
        TableColumnIds.DiagnosticReport,
        _tableColumnsService,
        [
            new(TableColumnKeys.Code, () => CodeHeader),
            new(TableColumnKeys.Message, () => MessageHeader),
            new(TableColumnKeys.Document, () => DocumentHeader),
            new(TableColumnKeys.Created, () => CreatedHeader),
            new(TableColumnKeys.Tags, () => TagsHeader),
        ]);

    /// <inheritdoc />
    public void Dispose()
    {
        _columns?.Dispose();
        _columns = null;
    }

    protected override void OnSearchChanged()
    {
        _searchQuery = null;
        Rows.Refresh();
    }

    [ObservableProperty]
    public partial IEnumerable<IDiagnosticFilter<DiagnosticReportItemViewModel>> SeverityFilters { get; set; } = [];
    partial void OnSeverityFiltersChanged(
        IEnumerable<IDiagnosticFilter<DiagnosticReportItemViewModel>> oldValue,
        IEnumerable<IDiagnosticFilter<DiagnosticReportItemViewModel>> newValue)
        => Rows.SetFilters("severity", newValue);

    [ObservableProperty]
    public partial IEnumerable<IDiagnosticFilter<DiagnosticReportItemViewModel>> Filters { get; set; } = [];
    partial void OnFiltersChanged(
        IEnumerable<IDiagnosticFilter<DiagnosticReportItemViewModel>> oldValue,
        IEnumerable<IDiagnosticFilter<DiagnosticReportItemViewModel>> newValue)
        => Rows.SetFilters("flags", newValue);

    [ObservableProperty]
    public partial DiagnosticReportItemViewModel? SelectedReport { get; set; }
    partial void OnSelectedReportChanged(DiagnosticReportItemViewModel? value)
    {
        if (value is not null) _activityStream.Publish(new FindingSelectedActivity(value.Code));
    }

    internal void SelectElement(ElementId elementId)
    {
        Document? targetdocument = _revitContext.ActiveDocument;
        if (targetdocument is null) return;

        _accentElementsServices.SelectElement(targetdocument, elementId);
    }


    private FilteredRowCollection<DiagnosticReportItemViewModel> Rows => field ??=
        new(
            [new SortDescription(nameof(DiagnosticReportItemViewModel.CodeSortKey), ListSortDirection.Ascending)],
            IsRowVisible,
            OnFilterToggled,
            TableColumnIds.DiagnosticReport,
            [
                new(TableColumnKeys.Code, nameof(DiagnosticReportItemViewModel.CodeSortKey)),
                new(TableColumnKeys.Message, nameof(DiagnosticReportItemViewModel.MessageText)),
                new(TableColumnKeys.Document, nameof(DiagnosticReportItemViewModel.DocumentTitle)),
                new(TableColumnKeys.Created, nameof(DiagnosticReportItemViewModel.Created)),
                new(TableColumnKeys.Tags, nameof(DiagnosticReportItemViewModel.TagsText)),
            ],
            _tableState);

    private DiagnosticSearchQuery SearchQuery => _searchQuery ??=
        DiagnosticSearchQuery.Parse(SearchField, SearchOptions.ToMatchOptions());

    private bool IsRowVisible(DiagnosticReportItemViewModel viewModel)
        => (string.IsNullOrEmpty(TargetDocumentTitle) || string.Equals(TargetDocumentTitle, viewModel.DocumentTitle))
        && DiagnosticFilterMatcher.Matches(SeverityFilters, viewModel)
        && DiagnosticFilterMatcher.Matches(Filters, viewModel)
        && SearchQuery.Matches(viewModel.Code, viewModel.MessageText, viewModel.Tags);

    protected override void RefreshRows() => Rows.Refresh();

    /// <summary>Resets the saved view of the table, keeping the selected document filter.</summary>
    protected override void OnResetView()
    {
        ResetViewState();
        _tableColumnsService.ResetView(TableColumnIds.DiagnosticReport);
        using (Rows.SuppressRefresh())
        {
            ResetSearch();
            _isResettingFilters = true;
            try
            {
                foreach (FilterViewModel<DiagnosticReportItemViewModel, DiagnosticSeverity> filter
                         in SeverityFilters.OfType<FilterViewModel<DiagnosticReportItemViewModel, DiagnosticSeverity>>())
                    filter.IsActive = true;
                foreach (FilterViewModel<DiagnosticReportItemViewModel, bool> filter
                         in Filters.OfType<FilterViewModel<DiagnosticReportItemViewModel, bool>>())
                    filter.IsActive = true;
            }
            finally
            {
                _isResettingFilters = false;
            }
        }

        Rows.Refresh();
        Rows.ResetSort();
    }

    protected override void OnDocumentRenamed(string oldTitle, string newTitle, bool renamed) =>
        _logger.LogDebug(
            "The document title changed from {OldTitle} to {NewTitle}; renamed findings: {Renamed}",
            oldTitle, newTitle, renamed);

    private void OnFilterToggled(string group, IDiagnosticFilter<DiagnosticReportItemViewModel> filter)
    {
        if (_isResettingFilters) return;

        _tableState.SetFilterActive(TableColumnIds.DiagnosticReport, group, filter.Key, filter.IsActive);
    }

    private void RefreshFilters()
    {
        // One pass instead of five Collection.Count(predicate) scans; the predicates passed
        // to the filters below stay unchanged, so matching behavior is identical.
        int messageCount = 0;
        int warningCount = 0;
        int errorCount = 0;
        int obsoleteCount = 0;
        int actualCount = 0;
        foreach (DiagnosticReportItemViewModel item in Collection)
        {
            switch (item.Severity)
            {
                case DiagnosticSeverity.Message: messageCount++; break;
                case DiagnosticSeverity.Warning: warningCount++; break;
                case DiagnosticSeverity.Error: errorCount++; break;
            }
            if (item.IsObsolete) obsoleteCount++;
            else actualCount++;
        }

        List<IDiagnosticFilter<DiagnosticReportItemViewModel>> severityFilters = [];

        severityFilters.Add(
            new DiagnosticSeverityFilterViewModel(
                IsFilterActive(TableFilterGroups.Severity, DiagnosticSeverity.Message),
                DiagnosticSeverity.Message,
                messageCount));
        severityFilters.Add(
            new DiagnosticSeverityFilterViewModel(
                IsFilterActive(TableFilterGroups.Severity, DiagnosticSeverity.Warning),
                DiagnosticSeverity.Warning,
                warningCount));
        severityFilters.Add(
            new DiagnosticSeverityFilterViewModel(
                IsFilterActive(TableFilterGroups.Severity, DiagnosticSeverity.Error),
                DiagnosticSeverity.Error,
                errorCount));

        using (Rows.SuppressRefresh())
        {
            SeverityFilters = severityFilters;

            List<IDiagnosticFilter<DiagnosticReportItemViewModel>> filters = [];

            filters.Add(new FilterViewModel<DiagnosticReportItemViewModel, bool>(
                IsFilterActive(TableFilterGroups.Flags, "obsolete"),
                true,
                obsoleteCount,
                item => item.IsObsolete,
                () => DiagnosticReportFilterLocalizations.GetString("Obsolete"),
                key: "obsolete"));
            filters.Add(new FilterViewModel<DiagnosticReportItemViewModel, bool>(
                IsFilterActive(TableFilterGroups.Flags, "actual"),
                false,
                actualCount,
                item => !item.IsObsolete,
                () => DiagnosticReportFilterLocalizations.GetString("Actual"),
                key: "actual"));

            Filters = filters;
        }

        Rows.Refresh();
    }

    private bool IsFilterActive(string filterGroup, Enum filterKey) =>
        _tableState.IsFilterActive(TableColumnIds.DiagnosticReport, filterGroup, filterKey.ToString());

    private bool IsFilterActive(string filterGroup, string filterKey) =>
        _tableState.IsFilterActive(TableColumnIds.DiagnosticReport, filterGroup, filterKey);

    protected async override Task OnInitializing(CancellationToken cancellationToken = default)
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        await base.OnInitializing(cancellationToken);
        RestoreSearch();
        // The rows outlive the run that created them, so their relative creation time is refreshed
        // while the pane is open instead of freezing at the moment each cell first appeared.
        StartRowAgeTicker();
        IDiagnosticCatalogSnapshotLease lease = _diagnosticCatalog.AcquireSnapshot();
        _catalogLease?.Dispose();
        _catalogLease = lease;
        RefreshTagIndex();
        _catalogChangesEnabled = true;
        _diagnosticCatalog.Changed += DiagnosticCatalog_Changed;

        _revitEventSource.Saving += RevitEventSource_Saving;
        _revitDocumentChangeSource.DocumentChanged += RevitDocumentChangeSource_DocumentChanged;
        _diagnosticReportReceiver.ReportSent += DiagnosticReportReceiver_DiagnosticReportSent;
        _diagnosticReportReceiver.ReportsSent += DiagnosticReportReceiver_DiagnosticReportsSent;
        _elementChangesReceiver.Sent += ElementChangesReceiver_ElementChangesSent;
        _ignoreListManager.EntriesRemoved += IgnoreListManager_EntriesRemoved;
        _refreshScheduler.RefreshRequested += DiagnosticRefreshScheduler_RefreshRequested;
        _alertService.Changed += AlertService_Changed;
        _alertQueue.PropertyChanged += AlertQueue_PropertyChanged;
        _alertQueue.Refresh();

        TargetDocumentTitle = _revitContext.ActiveDocument?.Title;
        LastActiveDocumentTitle = TargetDocumentTitle;
    }

    protected async override Task OnDeinitializing(CancellationToken cancellationToken = default)
    {
        StopRowAgeTicker();
        await RestoreActiveVisualizationAsync(cancellationToken);
        await RestoreHeatmapScheduledAsync(cancellationToken);
        _catalogChangesEnabled = false;
        _diagnosticCatalog.Changed -= DiagnosticCatalog_Changed;
        _revitEventSource.Saving -= RevitEventSource_Saving;
        _revitDocumentChangeSource.DocumentChanged -= RevitDocumentChangeSource_DocumentChanged;
        _diagnosticReportReceiver.ReportSent -= DiagnosticReportReceiver_DiagnosticReportSent;
        _diagnosticReportReceiver.ReportsSent -= DiagnosticReportReceiver_DiagnosticReportsSent;
        _elementChangesReceiver.Sent -= ElementChangesReceiver_ElementChangesSent;
        _ignoreListManager.EntriesRemoved -= IgnoreListManager_EntriesRemoved;
        _refreshScheduler.RefreshRequested -= DiagnosticRefreshScheduler_RefreshRequested;
        _alertService.Changed -= AlertService_Changed;
        _alertQueue.PropertyChanged -= AlertQueue_PropertyChanged;
        _refreshScheduler.ClearPending();
        _catalogLease?.Dispose();
        _catalogLease = null;
        _dispatcher = null;
        await base.OnDeinitializing(cancellationToken);
    }

    private void AlertService_Changed(object? sender, EventArgs args) =>
        RunOnReportDispatcher(() => _alertQueue.Refresh());

    private void AlertQueue_PropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (!string.Equals(args.PropertyName, nameof(AlertQueueViewModel.CurrentAlert), StringComparison.Ordinal)) return;
        OnPropertyChanged(nameof(CurrentAlert));
        OnPropertyChanged(nameof(HasAlerts));
    }

    /// <summary>Shows an inline notification in the report pane, replacing an earlier one with the same identity.</summary>
    internal void ShowReportAlert(
        string id,
        string title,
        string message,
        AlertSeverity severity = AlertSeverity.Warning)
    {
        try
        {
            _alertService.Show(new AlertRequest(id, AlertPlacement.DiagnosticReport, severity, title, message));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to show a report pane notification");
        }
    }

    private void RunOnReportDispatcher(Action action)
    {
        Dispatcher? dispatcher = _dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted) return;
        if (dispatcher.CheckAccess()) action();
        else _ = dispatcher.InvokeAsync(action);
    }

    private void DiagnosticCatalog_Changed(object? sender, DiagnosticCatalogChangedEventArgs args)
    {
        if (!_catalogChangesEnabled) return;
        Dispatcher? dispatcher = _dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted) return;
        if (!dispatcher.CheckAccess())
        {
            _ = dispatcher.InvokeAsync(() =>
            {
                if (_catalogChangesEnabled) ReplaceCatalogSnapshot(args.Origin);
            });
            return;
        }

        ReplaceCatalogSnapshot(args.Origin);
    }

    private void ReplaceCatalogSnapshot(DiagnosticCatalogChangeOrigin origin)
    {
        IDiagnosticCatalogSnapshotLease lease = _diagnosticCatalog.AcquireSnapshot();

        // A scope refresh only narrows the published checks. The findings already shown stay, because a
        // session that takes over the diagnostics list (the practical tour) must not erase the report it
        // is about to explain; its next run replaces the report anyway. Any other refresh may invalidate
        // the rows, so it clears them as before.
        if (origin is not DiagnosticCatalogChangeOrigin.Scope)
            Clear();

        IDiagnosticCatalogSnapshotLease? previous = _catalogLease;
        _catalogLease = lease;
        RefreshTagIndex();
        previous?.Dispose();
    }

    // Rebuilds the code-to-tags index from the current snapshot. A code that is no longer registered,
    // for example after its rule was removed from a configuration file, keeps no tags.
    private void RefreshTagIndex()
    {
        _tagsByCode.Clear();
        _elementRegistrationsByCode.Clear();
        _elementFixTitlesByCode.Clear();
        _documentRegistrationsByCode.Clear();
        DiagnosticCatalogSnapshot? snapshot = _catalogLease?.Snapshot;
        if (snapshot is null) return;

        IReadOnlyList<ElementDiagnosticRegistration> elementRegistrations = snapshot.ElementDiagnostics;
        for (int index = 0; index < elementRegistrations.Count; index++)
        {
            ElementDiagnosticRegistration registration = elementRegistrations[index];
            IDiagnosticIdentity identity = registration.Identity;
            _tagsByCode[identity.Code] = identity.Tags;
            _elementRegistrationsByCode[identity.Code] = registration;
        }

        IReadOnlyList<DocumentDiagnosticRegistration> documentRegistrations = snapshot.DocumentDiagnostics;
        for (int index = 0; index < documentRegistrations.Count; index++)
        {
            DocumentDiagnosticRegistration registration = documentRegistrations[index];
            IDiagnosticIdentity identity = registration.Identity;
            _tagsByCode[identity.Code] = identity.Tags;
            _documentRegistrationsByCode[identity.Code] = registration;
        }
    }

    // A finding visualization stays applied while the user keeps working in its document: they may
    // draw, edit and switch views without losing it. An explicit request, a deleted view or target,
    // a save and a live check that no longer finds the finding drop it.
    protected override void OnRevitChanged(RevitEventType revitEventType)
    {
        string? previousTitle = LastActiveDocumentTitle;
        string? currentTitle = _revitContext.ActiveDocument?.Title;
        LastActiveDocumentTitle = currentTitle;

        if (revitEventType is RevitEventType.DocumentSaved)
        {
            RenameRowsForSavedDocument(previousTitle, currentTitle, Collection);
            if (!string.Equals(TargetDocumentTitle, currentTitle, StringComparison.Ordinal))
                TargetDocumentTitle = currentTitle;
        }
        else
        {
            TargetDocumentTitle = currentTitle;
        }

        if (revitEventType is RevitEventType.DocumentClosed)
            ClearActiveVisualizationIfItsDocumentClosed();
        else if (revitEventType is RevitEventType.DocumentChanged)
            ClearActiveVisualizationIfItsViewWasDeleted();

        // A heat map belongs to the document whose view it colours, so switching to another document or
        // closing that document drops it. Any other Revit event, including a model change, keeps the
        // snapshot as it is.
        if (revitEventType is RevitEventType.DocumentFocusChanged or RevitEventType.DocumentClosed)
            RestoreHeatmapIfDocumentChanged();
    }

    // The report restores its visualization before Revit writes the document, so the view overrides
    // and the temporary filter never reach the file or the central model. The save event runs in an
    // API context where the document may still be modified.
    private void RevitEventSource_Saving(string documentTitle)
    {
        if (_activeVisualizationPipeline is null) return;
        if (_activeVisualizationDocument is not { IsValidObject: true } document) return;
        if (!string.Equals(document.Title, documentTitle, StringComparison.Ordinal)) return;

        try
        {
            RestoreActiveVisualization();
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to restore the active visualization before saving document {DocumentTitle}",
                documentTitle);
        }
    }

    private void ClearActiveVisualizationIfItsDocumentClosed()
    {
        if (_activeVisualizationPipeline is null) return;
        if (_activeVisualizationDocument is { IsValidObject: true }) return;

        _logger.LogInformation("The visualization document was closed; clearing the active visualization");
        ClearActiveVisualization();
    }

    private void ClearActiveVisualizationIfItsViewWasDeleted()
    {
        if (_activeVisualizationPipeline is null) return;
        if (_activeVisualizationDocument is not { IsValidObject: true } document) return;
        if (_activeVisualizationViewId is not { } viewId) return;
        if (document.GetElement(viewId) is View) return;

        _logger.LogInformation("The visualization view was deleted; clearing the active visualization");
        ClearActiveVisualization();
    }

    private void ElementChangesReceiver_ElementChangesSent(object? sender, ElementChangesSentEventArgs e)
    {
        // A paused report keeps the rows it shows, so a model change neither removes them nor schedules
        // a check of the changed elements. The change itself is not remembered: the pause only affects
        // updates that happen after it ends.
        if (!_documentChangesRefreshEnabled) return;

        var changes = e.Changes;

        Document? targetDocument = changes.Document;
        if (targetDocument is not { IsValidObject: true }) return;

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        ElementId[] modified = changes.Modified.ToArray();
        ElementId[] created = changes.Creared.ToArray();
        ElementId[] deleted = changes.Deleted.ToArray();
        const int SmallChangeLookupLimit = 10;

        string documentTitle = targetDocument.Title;
        IReadOnlyCollection<ElementId> ignoredElementIds = _refreshScheduler.GetIgnoredElements(targetDocument);
        bool removeIgnored = changes.Operation != UndoOperation.TransactionCommitted
            && ignoredElementIds.Count > 0;
        int lookupCount = modified.Length + deleted.Length + created.Length
            + (removeIgnored ? ignoredElementIds.Count : 0);
        HashSet<ElementId> toRefresh = [.. modified, .. created];
        int removedRowCount = 0;

        if (lookupCount <= SmallChangeLookupLimit)
        {
            // A single edit scans the report a few times. Building the index would allocate a map of
            // every row and dependency, which costs more than the scans and makes every small edit slower.
            foreach (ElementId id in modified)
            {
                foreach (DiagnosticReportItemViewModel target in GetTargetRows(targetDocument, id))
                {
                    if (RemoveRow(target) && target.Target is Element { IsValidObject: true } element)
                        toRefresh.Add(element.Id);
                }
            }

            foreach (ElementId id in deleted)
            {
                foreach (DiagnosticReportItemViewModel target in GetTargetRows(targetDocument, id))
                    RemoveRow(target);
            }

            foreach (ElementId id in created)
            {
                foreach (DiagnosticReportItemViewModel target in GetTargetRows(targetDocument, id))
                {
                    if (target.Target is Element { IsValidObject: true } element)
                        toRefresh.Add(element.Id);
                }
            }

            if (removeIgnored)
            {
                foreach (ElementId ignoredElementId in ignoredElementIds)
                {
                    foreach (DiagnosticReportItemViewModel row in GetTargetRows(targetDocument, ignoredElementId))
                        RemoveRow(row);
                }

                toRefresh.UnionWith(ignoredElementIds);
            }
        }
        else
        {
            // Many elements change together: build the row lookup once instead of scanning every row
            // for every element, then drop the matches in one collection reset.
            Dictionary<(string DocumentTitle, ElementId Id), List<DiagnosticReportItemViewModel>> rowsByKey = [];
            foreach (DiagnosticReportItemViewModel row in Collection)
            {
                if (!string.Equals(row.DocumentTitle, documentTitle, StringComparison.Ordinal)) continue;

                if (row.TargetElementId is { } targetId)
                    AddRow((documentTitle, targetId), row);

                foreach (ElementId dependencyId in row.TargetDependencyElementIds)
                    AddRow((documentTitle, dependencyId), row);
            }

            HashSet<DiagnosticReportItemViewModel> rowsToRemove = [];
            foreach (ElementId id in modified)
                AddRowsToRemove(id, addTargetToRefresh: true);
            foreach (ElementId id in deleted)
                AddRowsToRemove(id, addTargetToRefresh: false);

            foreach (ElementId id in created)
            {
                if (!rowsByKey.TryGetValue((documentTitle, id), out List<DiagnosticReportItemViewModel>? targets))
                    continue;

                foreach (DiagnosticReportItemViewModel target in targets)
                {
                    if (target.Target is Element { IsValidObject: true } element)
                        toRefresh.Add(element.Id);
                }
            }

            if (removeIgnored)
            {
                foreach (ElementId ignoredElementId in ignoredElementIds)
                    AddRowsToRemove(ignoredElementId, addTargetToRefresh: false);

                toRefresh.UnionWith(ignoredElementIds);
            }

            removedRowCount = rowsToRemove.Count;
            if (rowsToRemove.Count > 0)
            {
                if (Collection is BatchObservableCollection<DiagnosticReportItemViewModel> batch)
                    batch.RemoveRange(rowsToRemove);
                else
                    foreach (DiagnosticReportItemViewModel row in rowsToRemove)
                        Collection.Remove(row);
            }

            void AddRow(
                (string DocumentTitle, ElementId Id) key,
                DiagnosticReportItemViewModel row)
            {
                if (!rowsByKey.TryGetValue(key, out List<DiagnosticReportItemViewModel>? rows))
                {
                    rows = [];
                    rowsByKey[key] = rows;
                }

                rows.Add(row);
            }

            void AddRowsToRemove(ElementId id, bool addTargetToRefresh)
            {
                if (!rowsByKey.TryGetValue((documentTitle, id), out List<DiagnosticReportItemViewModel>? rows))
                    return;

                foreach (DiagnosticReportItemViewModel row in rows)
                {
                    if (!rowsToRemove.Add(row)) continue;

                    if (addTargetToRefresh && row.Target is Element { IsValidObject: true } element)
                        toRefresh.Add(element.Id);
                }
            }
        }

        if (_activeVisualizationPipeline is not null
            && _activeVisualizationDocument is { IsValidObject: true } activeDocument
            && activeDocument.Equals(targetDocument)
            && _activeVisualizationTargetId is { } activeTargetId
            && deleted.Any(id => id.Equals(activeTargetId)))
        {
            _logger.LogInformation(
                "The visualization target was deleted; restoring the visualization");
            RestoreActiveVisualizationOrSchedule();
        }

        _refreshScheduler.QueueRefresh(targetDocument, toRefresh);
        _logger.LogDebug(
            "Applied model changes to the report of {DocumentTitle}: {ModifiedCount} modified, {CreatedCount} created, {DeletedCount} deleted elements; removed {RemovedRowCount} of {ReportCount} rows in {ElapsedMilliseconds} ms",
            targetDocument.Title,
            modified.Length,
            created.Length,
            deleted.Length,
            removedRowCount,
            Collection.Count,
            stopwatch.ElapsedMilliseconds);

        bool RemoveRow(DiagnosticReportItemViewModel row)
        {
            if (!Collection.Remove(row)) return false;

            removedRowCount++;
            return true;
        }
    }

    // Entries removed in the Ignoring pane are a committed change of the stored list, not of the model,
    // so the element change event never names their targets. The removed entries are checked again here;
    // the identifiers of earlier ignores cover the rows a document-level entry suppressed.
    private void IgnoreListManager_EntriesRemoved(object? sender, IgnoreListEntriesRemovedEventArgs e)
    {
        if (!_documentChangesRefreshEnabled) return;

        Document? targetDocument = e.Document;
        if (targetDocument is not { IsValidObject: true }) return;

        HashSet<ElementId> toRefresh = [.. e.ElementIds, .. _refreshScheduler.GetIgnoredElements(targetDocument)];
        string documentTitle = targetDocument.Title;

        // One pass over the report instead of one scan per removed identifier: un-ignoring a whole
        // diagnostic names thousands of identifiers, and a scan for each of them is quadratic.
        List<DiagnosticReportItemViewModel> stale = [];
        foreach (DiagnosticReportItemViewModel row in Collection)
        {
            if (!string.Equals(row.DocumentTitle, documentTitle, StringComparison.Ordinal)) continue;

            if (row.TargetElementId is { } targetId && toRefresh.Contains(targetId))
            {
                stale.Add(row);
                continue;
            }

            foreach (ElementId dependencyId in row.TargetDependencyElementIds)
            {
                if (!toRefresh.Contains(dependencyId)) continue;

                stale.Add(row);
                break;
            }
        }

        RemoveRows(stale);
        _refreshScheduler.QueueRefresh(targetDocument, toRefresh);
    }

    private List<DiagnosticReportItemViewModel> GetTargetRows(Document document, ElementId id)
        => Collection
            .Where(i => i.DocumentTitle == document.Title
                && (Equals(i.TargetElementId, id) || i.TargetDependencyElementIds.Contains(id)))
            .ToList();

    // The scheduler decides when and what to check; the rows and the diagnostic runs stay here.
    private void DiagnosticRefreshScheduler_RefreshRequested(
        object? sender, DiagnosticRefreshRequestedEventArgs e)
    {
        foreach (DiagnosticRefreshBatch batch in e.Batches)
        {
            Document document = batch.Document;
            if (document is not { IsValidObject: true }) continue;

            if (batch.ElementIds.Count == 0)
            {
                if (!batch.IncludeDocumentDiagnostics) continue;

                RemoveDocumentRows(document);
                _diagnosticService.ExecuteDocumentDiagnostics(document);
                ClearActiveVisualizationIfItsFindingDisappeared(document);
                continue;
            }

            // The document rows the previous run produced are replaced by this one. Without the
            // removal every incremental run of a failing document diagnostic added a row.
            if (batch.IncludeDocumentDiagnostics) RemoveDocumentRows(document);
            _diagnosticService.Execute(
                document, batch.ElementIds, includeDocumentDiagnostics: batch.IncludeDocumentDiagnostics);
            ClearActiveVisualizationIfItsFindingDisappeared(document);
        }
    }

    // Document diagnostics report against the document itself, so their rows are recognized by the
    // document target rather than an element identifier.
    private void RemoveDocumentRows(Document document)
    {
        string documentTitle = document.Title;
        List<DiagnosticReportItemViewModel> rows = Collection
            .Where(item => item.Target is Document
                && string.Equals(item.DocumentTitle, documentTitle, StringComparison.Ordinal))
            .ToList();
        if (rows.Count == 0) return;

        foreach (DiagnosticReportItemViewModel row in rows)
            Collection.Remove(row);

        _logger.LogDebug(
            "Removed {RowCount} document report rows of {DocumentTitle} before the refresh",
            rows.Count, documentTitle);
    }

    private void DiagnosticReportReceiver_DiagnosticReportSent(object? sender, DiagnosticMessageSentEventArgs e)
    {
        DiagnosticReportItemViewModel item = CreateItem(e.Report, e.Report.Document.Title);
        Collection.Add(item);
        RefreshVisualizationState(item);
    }

    // The rows of a batch are created first and added with one collection notification. The two parts are
    // timed apart and reported by Refresh, because only the second one is saved by batching.
    private void DiagnosticReportReceiver_DiagnosticReportsSent(object? sender, DiagnosticReportsSentEventArgs e)
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        List<DiagnosticReportItemViewModel> items = new(e.Reports.Count);

        // The reports of a batch normally belong to one document, so its title is read from Revit once.
        Document? titledDocument = null;
        string documentTitle = string.Empty;
        foreach (DiagnosticReport report in e.Reports)
        {
            if (!ReferenceEquals(report.Document, titledDocument))
            {
                titledDocument = report.Document;
                documentTitle = report.Document.Title;
            }

            items.Add(CreateItem(report, documentTitle));
        }
        long created = System.Diagnostics.Stopwatch.GetTimestamp();

        if (Collection is BatchObservableCollection<DiagnosticReportItemViewModel> batchCollection)
            batchCollection.AddRange(items);
        else
            foreach (DiagnosticReportItemViewModel item in items)
                Collection.Add(item);

        foreach (DiagnosticReportItemViewModel item in items)
            RefreshVisualizationState(item);

        _batchRowCount += items.Count;
        _batchCreationTicks += created - started;
        _batchAdditionTicks += System.Diagnostics.Stopwatch.GetTimestamp() - created;
    }

    private int _batchRowCount;
    private long _batchCreationTicks;
    private long _batchAdditionTicks;

    private DiagnosticReportItemViewModel CreateItem(DiagnosticReport report, string documentTitle)
    {
        // Reports can outlive their targets: an element deleted or undone after the diagnostic ran
        // leaves a stale reference whose Id getter throws InvalidObjectException, so ids are read
        // defensively. A row with an unknown id stays visible, just without fixes or visualization.
        ElementId? targetElementId = (report.Target as Element) is { } targetElement
            ? TryGetElementId(targetElement)
            : null;

        // The show button is bound for every revealed row. The row stores only whether the pipelines
        // are non-empty; the pipeline objects wait for a menu or a command.
        int visualizationPipelineCount = 0;
        if (targetElementId is not null
            && report.Target is Element element
            && FindElementRegistration(report.Code) is { } registration)
        {
            visualizationPipelineCount = CountVisualizationPipelines(registration, element);
        }

        DiagnosticReportItemViewModel item = new() {
            Created = report.Created,
            ShowElementToolTipFormat = ShowElementToolTip,
            ExpandListToolTip = ExpandListToolTip,
            Code = report.Code,
            Template = report.Message.Format,
            Target = report.Target,
            TargetDependencies = report.TargetDependencies,
            TargetElementId = targetElementId,
            TargetDependencyElementIds = CreateTargetDependencyElementIds(report.TargetDependencies),
            HasVisualizationPipelines = visualizationPipelineCount > 0,
            HasMultipleVisualizationPipelines = visualizationPipelineCount > 1,
            Report = report,
            Owner = this,
            Args = CreateArguments(report.Message.Args),
            Severity = report.Severity,
            DocumentTitle = documentTitle,
            IsObsolete = report.IsObsolete,
            ObsoleteDescription = report.ObsoleteDescription,
            Tags = GetTags(report.Code),
        };
        return item;
    }

    private static ElementId[] CreateTargetDependencyElementIds(object[]? dependencies)
    {
        if (dependencies is not { Length: > 0 })
            return Array.Empty<ElementId>();

        List<ElementId>? ids = null;
        foreach (object dependency in dependencies)
        {
            if (dependency is not Element element) continue;

            if (TryGetElementId(element) is { } elementId)
                (ids ??= []).Add(elementId);
        }

        return ids is null ? Array.Empty<ElementId>() : [.. ids];
    }

    private static Dictionary<string, object> CreateArguments((string, object)[] args)
    {
        Dictionary<string, object> arguments = new(args.Length, StringComparer.Ordinal);
        foreach ((string name, object value) in args)
            arguments.Add(name, value);
        return arguments;
    }

    // Reads the id of an element that may already be deleted or undone. The Id getter of a stale
    // element throws InvalidObjectException instead of returning a value, even when IsValidObject
    // was true a moment earlier: rows are built lazily on the UI thread while the model can change
    // on the Revit thread in between.
    private static ElementId? TryGetElementId(Element element)
    {
        try
        {
            if (!element.IsValidObject) return null;
            return element.Id;
        }
        catch (Autodesk.Revit.Exceptions.InvalidObjectException)
        {
            return null;
        }
    }


    private static readonly DocumentationPage DiagnosticsOverviewPage = new("Checks overview", "Знакомство с проверками");

    /// <summary>
    /// Opens the documentation page of the module that registered the diagnostic in the default browser.
    /// </summary>
    /// <remarks>
    /// The page is resolved when the user asks for it, not when the row is created. A code that is no longer
    /// in the catalog, for example after its rule was removed from a configuration file, opens the
    /// diagnostics overview instead.
    /// </remarks>
    internal void OpenDocumentation(string code) => _documentationLauncher.Open(
        _catalogLease?.Snapshot.FindDocumentation(code) ?? DiagnosticsOverviewPage);

    private static readonly DocumentationPage PanePage = new("Warnings pane", "Панель предупреждений");

    #region [OpenHelp] Command - Open help

    /// <summary>Opens the documentation of this pane; bound to F1 over the pane's help tooltips.</summary>
    [RelayCommand]
    private void OpenHelp() => _documentationLauncher.Open(PanePage);

    #endregion


    private DiagnosticCatalogSnapshot GetCatalogSnapshot() =>
        _catalogLease?.Snapshot ?? throw new InvalidOperationException("The diagnostic catalog is not initialized.");

    private IReadOnlyList<string> GetTags(string code) =>
        _tagsByCode.TryGetValue(code, out IReadOnlyList<string>? tags) ? tags : DiagnosticTags.None;
}
