using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Revit.Context.Abstractions.Services;
using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Abstractions.Services;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.ViewModels;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Data;
using System.Windows.Threading;

namespace Revit.Linter.DiagnosticListPresenter.ViewModels;

[GenerateLocalizedProperties]
internal sealed partial class DiagnosticListViewModel : RevitInteractionViewModel, IDiagnosticListFilterReset
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IRevitContext _revitContext;
    private readonly IDiagnosticCatalog _diagnosticCatalog;
    private readonly IDocumentationLauncher _documentationLauncher;
    private readonly IUserInterfaceActivityStream _activityStream;
    private readonly IDialog _dialog;
    private readonly IConfirmationDialog _confirmationDialog;
    private readonly ILogger<DiagnosticListViewModel> _logger;
    private readonly IDiagnosticConfigurationWriter _configurationWriter;
    private readonly IConfigurationPaths _configurationPaths;
    private readonly IShellLauncher _shellLauncher;
    private readonly ITableColumnsService _tableColumnsService;
    private readonly ITableStateService _tableState;
    private readonly SearchHistoryViewModel _searchHistory;
    private readonly IDiagnosticRunDurationStore _runDurationStore;
    private readonly IAlertService _alertService;
    private readonly INewDiagnosticOffer _newDiagnosticOffer;
    private readonly IPreviewMode _previewMode;
    private IDiagnosticCatalogSnapshotLease? _catalogLease;
    private DiagnosticSearchQuery? _searchQuery;
    private bool _catalogChangesEnabled;
    private bool _isResettingFilters;
    private bool _isRestoringView;
    private Dispatcher? _dispatcher;

    /// <summary>Initializes the diagnostic-list view model and subscribes it to the catalog and alert changes.</summary>
    /// <param name="serviceProvider">Creates the view model of each diagnostic row.</param>
    /// <param name="revitContext">Provides the active document title that the rows show.</param>
    /// <param name="diagnosticCatalog">Provides the catalog snapshot that lists the diagnostics.</param>
    /// <param name="documentationLauncher">Opens the documentation pages of the pane and its diagnostics.</param>
    /// <param name="activityStream">Publishes completed UI workflow facts to optional observers.</param>
    /// <param name="dialog">Displays failures of the commands.</param>
    /// <param name="confirmationDialog">Asks the user to confirm resetting the settings.</param>
    /// <param name="logger">Records the failures of the commands.</param>
    /// <param name="configurationWriter">Persists the state of the diagnostics.</param>
    /// <param name="configurationPaths">Provides the configuration folder of the running Revit version.</param>
    /// <param name="shellLauncher">Opens the configuration folder in the file explorer.</param>
    /// <param name="tableColumnsService">Provides the visibility of the table columns.</param>
    /// <param name="tableState">Persists the table view, the search and the filters.</param>
    /// <param name="runDurationStore">Provides the recorded duration of every diagnostic.</param>
    /// <param name="alertService">Provides the inline alerts of the pane.</param>
    /// <param name="newDiagnosticOffer">Tracks the diagnostics the user has not seen yet.</param>
    /// <param name="previewMode">Tells whether the checks that are still in preview are shown.</param>
    /// <param name="revitEventSource">Publishes the Revit application events the view model reacts to.</param>
    public DiagnosticListViewModel(
        IServiceProvider serviceProvider,
        IRevitContext revitContext,
        IDiagnosticCatalog diagnosticCatalog,
        IDocumentationLauncher documentationLauncher,
        IUserInterfaceActivityStream activityStream,
        IDialog dialog,
        IConfirmationDialog confirmationDialog,
        ILogger<DiagnosticListViewModel> logger,
        IDiagnosticConfigurationWriter configurationWriter,
        IConfigurationPaths configurationPaths,
        IShellLauncher shellLauncher,
        ITableColumnsService tableColumnsService,
        ITableStateService tableState,
        IDiagnosticRunDurationStore runDurationStore,
        IAlertService alertService,
        INewDiagnosticOffer newDiagnosticOffer,
        IPreviewMode previewMode,
        IRevitEventSource revitEventSource) : base(revitEventSource)
    {
        _serviceProvider = serviceProvider;
        _revitContext = revitContext;
        _diagnosticCatalog = diagnosticCatalog;
        _documentationLauncher = documentationLauncher;
        _activityStream = activityStream;
        _dialog = dialog;
        _confirmationDialog = confirmationDialog;
        _logger = logger;
        _configurationWriter = configurationWriter;
        _configurationPaths = configurationPaths;
        _shellLauncher = shellLauncher;
        _tableColumnsService = tableColumnsService;
        _tableState = tableState;
        _searchHistory = new(tableState, TableColumnIds.Diagnostics);
        _runDurationStore = runDurationStore;
        _alertService = alertService;
        _newDiagnosticOffer = newDiagnosticOffer;
        _previewMode = previewMode;
    }

    [ObservableProperty]
    public partial ObservableCollection<DiagnosticItemViewModel> Collection { get; private set; } = null!;
    partial void OnCollectionChanged(ObservableCollection<DiagnosticItemViewModel> value)
    {
        Rows.Attach(value);
        CollectionViewSource = Rows.ViewSource;
        RefreshFilters();
    }

    [ObservableProperty]
    public partial CollectionViewSource? CollectionViewSource { get; private set; }

    /// <summary>Gets the inline alert shown now; the remaining alerts wait in the alert service.</summary>
    [ObservableProperty]
    public partial AlertViewModel? CurrentAlert { get; private set; }

    /// <summary>Gets whether the pane has an inline alert to show.</summary>
    public bool HasAlerts => CurrentAlert is not null;

    partial void OnCurrentAlertChanged(AlertViewModel? value) => OnPropertyChanged(nameof(HasAlerts));

    /// <summary>Gets or sets whether the pane shows the checks that are still in preview.</summary>
    public bool IsPreviewModeEnabled
    {
        get => _previewMode.IsEnabled;
        set
        {
            if (value == _previewMode.IsEnabled) return;
            _previewMode.SetEnabled(value);
            OnPropertyChanged();
        }
    }

    /// <summary>Gets the popup that hides and shows the data columns of the table.</summary>
    /// <remarks>The action columns have no key, so they are not listed and always stay visible.</remarks>
    public TableColumnsViewModel Columns => field ??= new(
        TableColumnIds.Diagnostics,
        _tableColumnsService,
        [
            new(TableColumnKeys.IsActive, () => IsActiveHeader),
            new(TableColumnKeys.Code, () => CodeHeader),
            new(TableColumnKeys.Severity, () => SeverityHeader),
            new(TableColumnKeys.Description, () => DescriptionHeader),
            new(TableColumnKeys.Tags, () => TagsHeader),
            new(TableColumnKeys.LastRun, () => LastRunHeader),
        ]);

    [ObservableProperty]
    public partial string SearchField { get; set; } = string.Empty;
    partial void OnSearchFieldChanged(string value)
    {
        _searchQuery = null;
        // Search typing refreshes the list immediately; the tour observes the typed text
        // separately, so typing alone never completes a step that also asks for filter actions.
        Rows.Refresh();
        if (!_isRestoringView)
            _activityStream.Publish(new DiagnosticSearchChangedActivity(value));
        SaveSearch(remember: true);
    }

    /// <summary>Gets the recent search texts of the diagnostics search box, newest first.</summary>
    public ObservableCollection<string> SearchHistory => _searchHistory.Items;

    /// <summary>Gets the switches that match the case and the whole words of the search text.</summary>
    public SearchOptionsViewModel SearchOptions => field ??= new(OnSearchOptionsChanged);

    private void OnSearchOptionsChanged()
    {
        _searchQuery = null;
        Rows.Refresh();
        SaveSearch();
    }

    [ObservableProperty]
    public partial IEnumerable<IDiagnosticFilter<DiagnosticItemViewModel>> Filters { get; private set; } = [];
    partial void OnFiltersChanged(
        IEnumerable<IDiagnosticFilter<DiagnosticItemViewModel>> oldValue,
        IEnumerable<IDiagnosticFilter<DiagnosticItemViewModel>> newValue)
        => Rows.SetFilters("target-type", newValue);

    /// <summary>Restores the default view: empty search, every filter enabled and the default sort order.</summary>
    /// <remarks>
    /// A guided session that needs a specific row on top resets the view first, so a search, filter or
    /// column sort left over from earlier work cannot hide that row. The reset lasts for the session and
    /// does not replace the view saved for the next start.
    /// </remarks>
    public void ResetSearchAndFilters()
    {
        using (Rows.SuppressRefresh())
        {
            _isResettingFilters = true;
            try
            {
                SearchField = string.Empty;
                SearchOptions.MatchCase = false;
                SearchOptions.MatchWholeWord = false;
                foreach (DiagnosticTargetTypeFilterViewModel filter in Filters.OfType<DiagnosticTargetTypeFilterViewModel>())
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

    #region [FilterByTag] Command - Filter by tag

    /// <summary>
    /// Puts a row tag into the search box, so the list shows the diagnostics that carry it.
    /// </summary>
    /// <param name="tag">The tag clicked in a row.</param>
    [RelayCommand]
    private void FilterByTag(string? tag)
    {
        if (tag is null || string.IsNullOrWhiteSpace(tag)) return;
        SearchField = DiagnosticSearchQuery.FormatTag(tag);
    }

    #endregion

    #region [CheckAll] Command - Check all

    /// <summary> Check all </summary>
    private static readonly DocumentationPage PanePage = new("Diagnostic list pane", "Панель проверок");

    /// <summary>Opens the documentation of this pane; bound to F1 over the pane's help tooltips.</summary>
    [RelayCommand]
    private void OpenHelp() => _documentationLauncher.Open(PanePage);

    private static readonly DocumentationPage DiagnosticsOverviewPage = new("Checks overview", "Знакомство с проверками");

    /// <summary>
    /// Opens the documentation page of the module that registered the diagnostic.
    /// </summary>
    /// <remarks>
    /// The page is resolved when the user asks for it, not when the row is created. A code that is no longer
    /// in the catalog, for example after its rule was removed from a configuration file, opens the
    /// diagnostics overview instead.
    /// </remarks>
    private void OpenDocumentation(string code) => _documentationLauncher.Open(
        _catalogLease?.Snapshot.FindDocumentation(code) ?? DiagnosticsOverviewPage);

    [RelayCommand]
    private void CheckAll()
        => UpdateIsActive(Collection, _ => true);

    #endregion

    #region [OpenConfigurationFolder] Command - Open configuration folder

    /// <summary>Opens the configuration folder for the running Revit version.</summary>
    [RelayCommand]
    private async Task OpenConfigurationFolder(CancellationToken cancellationToken)
    {
        try
        {
            string directory = _configurationPaths.Directory;
            if (!Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            // The shell launcher reports a refused launch itself; the command only records the completed
            // user action, so an opening failure does not also raise a second dialog here.
            if (_shellLauncher.OpenFolder(directory))
                _activityStream.Publish(new ConfigurationFolderOpenedActivity());
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to prepare the diagnostic configuration folder");
            await _dialog.Show(
                new DialogRequest(GetLocalizedString("configurationFolder_openFailed_message", exception.Message)),
                cancellationToken);
        }
    }

    #endregion

    #region [UncheckAll] Command - Uncheck all

    /// <summary> Uncheck all </summary>
    [RelayCommand]
    private void UncheckAll()
        => UpdateIsActive(Collection, _ => false);

    #endregion

    #region [InvertAll] Command - Invert all

    /// <summary> Invert all </summary>
    [RelayCommand]
    private void InvertAll()
        => UpdateIsActive(Collection, value => !value);

    #endregion

    #region [CheckVisible] Command - Check visible

    /// <summary> Check visible </summary>
    [RelayCommand]
    private void CheckVisible()
        => UpdateIsActive(CollectionViewSource!.View.Cast<DiagnosticItemViewModel>(), _ => true);

    #endregion

    #region [UncheckVisible] Command - Uncheck visible

    /// <summary> Uncheck visible </summary>
    [RelayCommand]
    private void UncheckVisible()
        => UpdateIsActive(CollectionViewSource!.View.Cast<DiagnosticItemViewModel>(), _ => false);

    #endregion

    #region [InvertVisible] Command - Invert visible

    /// <summary> Invert visible </summary>
    [RelayCommand]
    private void InvertVisible()
        => UpdateIsActive(CollectionViewSource!.View.Cast<DiagnosticItemViewModel>(), value => !value);

    #endregion

    #region [ResetSettings] Command - Reset settings

    /// <summary>Clears saved check settings and restores the values from the rules.</summary>
    /// <remarks>
    /// Clearing the persisted overrides falls back to the configuration defaults through the
    /// override subscriptions and publishes no selection activity, so an active practical tour
    /// cannot advance spuriously.
    /// </remarks>
    [RelayCommand]
    private async Task ResetSettings(CancellationToken cancellationToken)
    {
        bool confirmed = await _confirmationDialog.Show(
            new ConfirmationDialogRequest(
                GetLocalizedString("resetConfirm_message"),
                GetLocalizedString("resetConfirmButton_text")),
            cancellationToken);
        if (!confirmed) return;

        try
        {
            _configurationWriter.ResetBuiltInOverrides();
            _diagnosticCatalog.Refresh();
            _logger.LogInformation("Diagnostic settings were reset to their defaults");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to reset diagnostic settings");
            await _dialog.Show(
                new DialogRequest(GetLocalizedString("resetFailed_message", exception.Message)),
                cancellationToken);
        }
    }

    #endregion

    /// <summary>Rebuilds the catalog after a row changed the set of configured rules.</summary>
    /// <remarks>
    /// The writer suppresses the file watcher around its own write, so the pane must ask for the new
    /// snapshot itself; only a full refresh can add or remove a row.
    /// </remarks>
    private void RefreshCatalog() => _diagnosticCatalog.Refresh();

    private void UpdateIsActive(
        IEnumerable<DiagnosticItemViewModel> source,
        Func<bool, bool> transform)
    {
        var items = source.ToArray();

        // Only genuine transitions are written and published. Each write persists the same state to the
        // configuration file the row came from, so a bulk action over hidden rules cannot occur: hidden
        // rows are never part of the collection.
        List<(DiagnosticItemViewModel Item, DiagnosticRuleStateUpdate Update)> changes = [];
        foreach (DiagnosticItemViewModel item in items)
        {
            bool before = item.IsActive;
            bool after = transform(before);
            if (after == before) continue;
            if (item.CreateStateUpdate(after) is { } update)
                changes.Add((item, update));
        }

        // One batch per configuration file: a bulk action rewrites each file once instead of once per
        // row, and the rows of a failed file keep their previous state.
        foreach (var file in changes.GroupBy(
                     change => change.Item.ConfigurationPath!,
                     StringComparer.OrdinalIgnoreCase))
        {
            DiagnosticRuleStateUpdate[] updates = file.Select(change => change.Update).ToArray();
            try
            {
                _configurationWriter.UpdateStates(file.Key, updates);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Failed to persist the state of {DiagnosticCount} diagnostics to {ConfigurationPath}",
                    updates.Length, file.Key);
                continue;
            }

            foreach (var change in file)
                change.Item.ApplyPersistedState(change.Update.IsActive, change.Update.Severity);

            // A bulk action answers the offer for every new diagnostic it changed.
            List<string> acknowledged = file
                .Where(change => change.Item.IsNew)
                .Select(change => change.Item.Code)
                .ToList();
            if (acknowledged.Count > 0) _newDiagnosticOffer.Acknowledge(acknowledged);
        }
    }

    private FilteredRowCollection<DiagnosticItemViewModel> Rows => field ??=
        new(
            [
                new SortDescription(nameof(DiagnosticItemViewModel.IsTour), ListSortDirection.Descending),
                new SortDescription(nameof(DiagnosticItemViewModel.IsDebug), ListSortDirection.Descending),
                new SortDescription(nameof(DiagnosticItemViewModel.CodeSortKey), ListSortDirection.Ascending),
            ],
            IsRowVisible,
            OnFilterToggled,
            TableColumnIds.Diagnostics,
            [
                new(TableColumnKeys.IsActive, nameof(DiagnosticItemViewModel.IsActive)),
                new(TableColumnKeys.Code, nameof(DiagnosticItemViewModel.CodeSortKey)),
                new(TableColumnKeys.Severity, nameof(DiagnosticItemViewModel.Severity)),
                new(TableColumnKeys.Description, nameof(DiagnosticItemViewModel.Description)),
                new(TableColumnKeys.Tags, nameof(DiagnosticItemViewModel.TagsText)),
                new(TableColumnKeys.LastRun, nameof(DiagnosticItemViewModel.LastRunDurationSortKey)),
            ],
            _tableState);

    private DiagnosticSearchQuery SearchQuery => _searchQuery ??=
        DiagnosticSearchQuery.Parse(SearchField, SearchOptions.ToMatchOptions());

    private bool IsRowVisible(DiagnosticItemViewModel viewModel)
        => Filters.Any(filter => filter.IsActive && filter.IsValid(viewModel))
        && SearchQuery.Matches(viewModel.Code, viewModel.Description.ToString(), viewModel.Tags);

    private void OnFilterToggled(string group, IDiagnosticFilter<DiagnosticItemViewModel> filter)
    {
        if (_isResettingFilters) return;

        _activityStream.Publish(new DiagnosticListFilteredActivity());
        _tableState.SetFilterActive(TableColumnIds.Diagnostics, group, filter.Key, filter.IsActive);
    }

    private void SaveSearch(bool remember = false)
    {
        if (_isRestoringView || _isResettingFilters) return;

        if (remember)
        {
            _tableState.ApplySearch(
                TableColumnIds.Diagnostics, SearchField, SearchOptions.MatchCase, SearchOptions.MatchWholeWord);
            _searchHistory.Refresh();
        }
        else
        {
            _tableState.SetSearch(
                TableColumnIds.Diagnostics, SearchField, SearchOptions.MatchCase, SearchOptions.MatchWholeWord);
        }
    }

    private void RestoreViewState()
    {
        TableSearchPreference? search = _tableState.GetSearch(TableColumnIds.Diagnostics);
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

    /// <summary>Rebuilds the filters of the current rows and keeps their live state.</summary>
    /// <remarks>
    /// A catalog change replaces the rows, not the user's filter choice, so an existing filter keeps its
    /// state and only a target type without a filter reads the saved one. Reading the saved state on every
    /// refresh would undo a view reset that a guided session applies for its own duration.
    /// </remarks>
    private void RefreshFilters()
    {
        Dictionary<TargetType, bool> current = Filters
            .OfType<DiagnosticTargetTypeFilterViewModel>()
            .ToDictionary(filter => filter.Value, filter => filter.IsActive);

        Filters = Enum.GetValues(typeof(TargetType))
            .Cast<TargetType>()
            .Select(targetType => new DiagnosticTargetTypeFilterViewModel(
                current.TryGetValue(targetType, out bool isActive)
                    ? isActive
                    : _tableState.IsFilterActive(
                        TableColumnIds.Diagnostics, TableFilterGroups.TargetType, targetType.ToString()),
                targetType,
                Collection.Count(item => item.TargetType == targetType)))
            .Where(filter => filter is DiagnosticTargetTypeFilterViewModel { Count: > 0 })
            .ToArray();
    }

    protected override async Task OnInitializing(CancellationToken cancellationToken = default)
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        await base.OnInitializing(cancellationToken);
        RestoreViewState();
        _alertService.Changed += AlertService_Changed;
        _newDiagnosticOffer.Changed += NewDiagnosticOffer_Changed;
        _previewMode.Changed += PreviewMode_Changed;
        SyncAlerts();
        ReplaceCatalogSnapshot();
        _catalogChangesEnabled = true;
        _diagnosticCatalog.Changed += DiagnosticCatalog_Changed;
        _runDurationStore.Changed += RunDurationStore_Changed;
    }

    protected override async Task OnDeinitializing(CancellationToken cancellationToken = default)
    {
        _catalogChangesEnabled = false;
        _diagnosticCatalog.Changed -= DiagnosticCatalog_Changed;
        _runDurationStore.Changed -= RunDurationStore_Changed;
        _alertService.Changed -= AlertService_Changed;
        _newDiagnosticOffer.Changed -= NewDiagnosticOffer_Changed;
        _previewMode.Changed -= PreviewMode_Changed;
        _catalogLease?.Dispose();
        _catalogLease = null;
        _dispatcher = null;
        await base.OnDeinitializing(cancellationToken);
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
                if (_catalogChangesEnabled) ReplaceCatalogSnapshot();
            });
            return;
        }

        ReplaceCatalogSnapshot();
    }

    private void AlertService_Changed(object? sender, EventArgs args) => RunOnDispatcher(SyncAlerts);

    private void NewDiagnosticOffer_Changed(object? sender, EventArgs args) => RunOnDispatcher(ApplyPendingMarks);

    private void PreviewMode_Changed(object? sender, EventArgs args) =>
        RunOnDispatcher(() => OnPropertyChanged(nameof(IsPreviewModeEnabled)));

    private void RunOnDispatcher(Action action)
    {
        Dispatcher? dispatcher = _dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted) return;
        if (dispatcher.CheckAccess()) action();
        else _ = dispatcher.InvokeAsync(action);
    }

    /// <summary>Shows the first inline alert of the pane; the others wait their turn in the alert service.</summary>
    private void SyncAlerts()
    {
        IReadOnlyList<Alert> alerts = _alertService.GetAlerts(AlertPlacement.Diagnostics);
        if (alerts.Count == 0)
        {
            CurrentAlert = null;
            return;
        }

        Alert current = alerts[0];
        CurrentAlert = new AlertViewModel(
            current,
            () => _alertService.Dismiss(current.Id),
            index => _alertService.InvokeAction(current.Id, index),
            counterText: alerts.Count > 1 ? $"1 / {alerts.Count}" : null);
    }

    /// <summary>Marks the rows of the diagnostics that are still new.</summary>
    private void ApplyPendingMarks()
    {
        HashSet<string> newCodes = new(_newDiagnosticOffer.NewCodes, StringComparer.Ordinal);
        foreach (DiagnosticItemViewModel item in Collection)
            item.SetIsNew(newCodes.Contains(item.Code));
    }

    private void RunDurationStore_Changed(object? sender, DiagnosticRunDurationChangedEventArgs args)
    {
        Dispatcher? dispatcher = _dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted) return;
        if (!dispatcher.CheckAccess())
        {
            _ = dispatcher.InvokeAsync(() => ApplyRunDuration(args));
            return;
        }

        ApplyRunDuration(args);
    }

    /// <summary>Shows the recorded values of the document that became active.</summary>
    protected override void OnRevitChanged(RevitEventType revitEventType)
    {
        // Only another active document changes the values the pane shows; ordinary edits leave the
        // recorded durations untouched.
        if (revitEventType is not (RevitEventType.DocumentFocusChanged
            or RevitEventType.DocumentOpened
            or RevitEventType.DocumentCreated
            or RevitEventType.DocumentClosed)) return;

        Dispatcher? dispatcher = _dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted) return;
        if (!dispatcher.CheckAccess())
        {
            _ = dispatcher.InvokeAsync(ApplyRunDurations);
            return;
        }

        ApplyRunDurations();
    }

    private void ApplyRunDuration(DiagnosticRunDurationChangedEventArgs args)
    {
        if (!string.Equals(args.DocumentTitle, ActiveDocumentTitle(), StringComparison.Ordinal)) return;
        DiagnosticItemViewModel? item = Collection.FirstOrDefault(row => row.Code == args.DiagnosticCode);
        if (item is not null) ApplyRunDuration(item, args.DocumentTitle);
    }

    private void ApplyRunDuration(DiagnosticItemViewModel item) => ApplyRunDuration(item, ActiveDocumentTitle());

    private void ApplyRunDuration(DiagnosticItemViewModel item, string? documentTitle) =>
        item.ApplyRunDuration(
            documentTitle is not null
            && _runDurationStore.TryGetDuration(documentTitle, item.Code, out TimeSpan duration)
                ? duration
                : (TimeSpan?)null);

    private void ApplyRunDurations()
    {
        string? documentTitle = ActiveDocumentTitle();
        foreach (DiagnosticItemViewModel item in Collection)
            ApplyRunDuration(item, documentTitle);
    }

    private string? ActiveDocumentTitle() => _revitContext.ActiveDocument?.Title;

    private void ReplaceCatalogSnapshot()
    {
        List<DiagnosticItemViewModel> items = [];
        HashSet<string> newCodes = new(_newDiagnosticOffer.NewCodes, StringComparer.Ordinal);
        IDiagnosticCatalogSnapshotLease lease = _diagnosticCatalog.AcquireSnapshot();
        try
        {
            DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
            foreach (ElementDiagnosticRegistration registration in snapshot.ElementDiagnostics)
            {
                if (registration.State.IsHidden) continue;
                var viewModel = _serviceProvider.GetRequiredService<DiagnosticItemViewModel>();
                viewModel.Initialize(
                    registration,
                    () => OpenDocumentation(registration.Identity.Code),
                    PublishSelectionChanged,
                    RefreshCatalog,
                    isNew: newCodes.Contains(registration.Identity.Code));
                ApplyRunDuration(viewModel);
                items.Add(viewModel);
            }
            foreach (DocumentDiagnosticRegistration registration in snapshot.DocumentDiagnostics)
            {
                if (registration.State.IsHidden) continue;
                var viewModel = _serviceProvider.GetRequiredService<DiagnosticItemViewModel>();
                viewModel.Initialize(
                    registration,
                    () => OpenDocumentation(registration.Identity.Code),
                    PublishSelectionChanged,
                    RefreshCatalog,
                    isNew: newCodes.Contains(registration.Identity.Code));
                ApplyRunDuration(viewModel);
                items.Add(viewModel);
            }

            Collection = new(items);
            _catalogLease?.Dispose();
            _catalogLease = lease;
        }
        catch
        {
            lease.Dispose();
            throw;
        }
    }

    /// <summary>Publishes a selection change together with the complete set of enabled diagnostics.</summary>
    /// <remarks>
    /// The activity carries every enabled code so an observer can require one specific diagnostic to be the
    /// only enabled check, without counting the separate per-row events itself.
    /// </remarks>
    private void PublishSelectionChanged(DiagnosticItemViewModel changed)
    {
        string[] activeCodes = Collection
            .Where(item => item.IsActive)
            .Select(item => item.Code)
            .ToArray();
        _activityStream.Publish(new DiagnosticSelectionChangedActivity(
            changed.Code,
            changed.IsActive,
            activeCodes));
    }
}
