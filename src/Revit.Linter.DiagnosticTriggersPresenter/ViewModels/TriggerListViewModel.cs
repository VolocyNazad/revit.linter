using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticTriggerConfiguration.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.Abstractions.Services;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.DiagnosticTriggersPresenter.ViewModels;

/// <summary>Presents the configured diagnostic triggers and their active state.</summary>
[GenerateLocalizedProperties]
internal sealed partial class TriggerListViewModel : SearchPaneViewModel, IDisposable
{
    private static readonly DocumentationPage PanePage = new("Diagnostic triggers", "Триггеры проверок");

    private readonly ITriggerList _triggerList;
    private readonly IConfigurationPaths _configurationPaths;
    private readonly IShellLauncher _shellLauncher;
    private readonly IDocumentationLauncher _documentationLauncher;
    private readonly IDialog _dialog;
    private readonly IConfirmationDialog _confirmationDialog;
    private readonly ITableColumnsService _tableColumnsService;
    private readonly ILogger<TriggerListViewModel> _logger;
    private readonly IAlertService _alertService;
    private readonly AlertQueueViewModel _alertQueue;
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private bool _suppressRefresh;
    private bool _isResettingFilters;
    private bool _disposed;
    private FilteredRowCollection<TriggerItemViewModel>? _rows;
    private TableColumnsViewModel? _columns;

    public TriggerListViewModel(
        ITriggerList triggerList,
        IConfigurationPaths configurationPaths,
        IShellLauncher shellLauncher,
        IDocumentationLauncher documentationLauncher,
        IDialog dialog,
        IConfirmationDialog confirmationDialog,
        IRevitEventSource revitEventSource,
        ITableColumnsService tableColumnsService,
        ITableStateService tableState,
        IAlertService alertService,
        ILogger<TriggerListViewModel> logger)
        : base(revitEventSource, tableState, TableColumnIds.Triggers)
    {
        _triggerList = triggerList;
        _configurationPaths = configurationPaths;
        _shellLauncher = shellLauncher;
        _documentationLauncher = documentationLauncher;
        _dialog = dialog;
        _confirmationDialog = confirmationDialog;
        _tableColumnsService = tableColumnsService;
        _logger = logger;
        _alertService = alertService;
        _alertQueue = new AlertQueueViewModel(alertService, AlertPlacement.Triggers);
        Triggers = [];
        _triggerList.Changed += OnTriggerListChanged;
        alertService.Changed += AlertService_Changed;
        _alertQueue.PropertyChanged += AlertQueue_PropertyChanged;
        _alertQueue.Refresh();
        Refresh();
    }

    /// <summary>Gets the inline alert shown now; the remaining alerts wait in the alert service.</summary>
    public AlertViewModel? CurrentAlert => _alertQueue.CurrentAlert;

    /// <summary>Gets whether the pane has an inline alert to show.</summary>
    public bool HasAlerts => _alertQueue.HasAlerts;

    /// <summary>Gets the configured triggers.</summary>
    [ObservableProperty]
    public partial ObservableCollection<TriggerItemViewModel> Triggers { get; private set; }

    partial void OnTriggersChanged(ObservableCollection<TriggerItemViewModel> value)
    {
        Rows.Attach(value);
        CollectionViewSource = Rows.ViewSource;
    }

    /// <summary>Gets the filtered and sorted view of the triggers.</summary>
    [ObservableProperty]
    public partial CollectionViewSource? CollectionViewSource { get; private set; }

    /// <summary>Gets the filters that hide triggers by their active state.</summary>
    [ObservableProperty]
    public partial IEnumerable<IDiagnosticFilter<TriggerItemViewModel>> Filters { get; private set; } = [];

    partial void OnFiltersChanged(
        IEnumerable<IDiagnosticFilter<TriggerItemViewModel>> oldValue,
        IEnumerable<IDiagnosticFilter<TriggerItemViewModel>> newValue) =>
        Rows.SetFilters(TableFilterGroups.TriggerState, newValue);

    /// <summary>Gets whether no trigger is configured.</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; private set; }

    /// <summary>Gets the popup that hides and shows the data columns of the table.</summary>
    public TableColumnsViewModel Columns => _columns ??= new(
        TableColumnIds.Triggers,
        _tableColumnsService,
        [
            new(TableColumnKeys.IsActive, () => IsActiveHeader),
            new(TableColumnKeys.Name, () => NameHeader),
            new(TableColumnKeys.When, () => WhenHeader),
            new(TableColumnKeys.Document, () => DocumentHeader),
            new(TableColumnKeys.Checks, () => ChecksHeader),
            new(TableColumnKeys.Report, () => ReportHeader),
        ]);

    /// <summary>Opens the trigger configuration in its associated application.</summary>
    [RelayCommand]
    private async Task OpenConfiguration(CancellationToken cancellationToken) =>
        await OpenConfigAsync(static (launcher, path) => launcher.Open(path), cancellationToken);

    /// <summary>Opens the trigger configuration through the Windows "Open with" dialog.</summary>
    [RelayCommand]
    private async Task OpenConfigurationWith(CancellationToken cancellationToken) =>
        await OpenConfigAsync(static (launcher, path) => launcher.OpenWith(path), cancellationToken);

    /// <summary>Opens the trigger configuration in Notepad.</summary>
    [RelayCommand]
    private async Task OpenConfigurationInNotepad(CancellationToken cancellationToken) =>
        await OpenConfigAsync(static (launcher, path) => launcher.OpenInNotepad(path), cancellationToken);

    /// <summary>Shows the trigger configuration selected in File Explorer.</summary>
    [RelayCommand]
    private async Task RevealConfigurationInExplorer(CancellationToken cancellationToken) =>
        await OpenConfigAsync(static (launcher, path) => launcher.RevealInExplorer(path), cancellationToken);

    /// <summary>Opens the configuration folder of the running Revit version.</summary>
    [RelayCommand]
    private async Task OpenConfigurationFolder(CancellationToken cancellationToken)
    {
        try
        {
            string directory = _configurationPaths.Directory;
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            _shellLauncher.OpenFolder(directory);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to open the trigger configuration folder");
            await _dialog.Show(
                new DialogRequest(GetLocalizedString("configurationFolder_openFailed_message", exception.Message)),
                cancellationToken);
        }
    }

    /// <summary>Opens the documentation of the trigger pane.</summary>
    [RelayCommand]
    private void OpenHelp() => _documentationLauncher.Open(PanePage);

    #region [DeleteTrigger] Command - Delete trigger

    /// <summary>Deletes a trigger from its configuration file after confirmation.</summary>
    /// <param name="item">The trigger row to delete.</param>
    /// <param name="cancellationToken">A token that can cancel the confirmation dialog.</param>
    [RelayCommand]
    private async Task DeleteTrigger(TriggerItemViewModel? item, CancellationToken cancellationToken)
    {
        if (item is null) return;

        bool confirmed = await _confirmationDialog.Show(
            new ConfirmationDialogRequest(
                GetLocalizedString("deleteTriggerConfirm_message", item.Name),
                GetLocalizedString("deleteTrigger_text")),
            cancellationToken);
        if (!confirmed) return;

        try
        {
            _suppressRefresh = true;
            _triggerList.DeleteTrigger(item.Name);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to delete trigger {TriggerName}", item.Name);
            await ShowErrorAsync(GetLocalizedString("deleteTriggerFailed_message", item.Name, exception.Message));
            return;
        }
        finally
        {
            _suppressRefresh = false;
        }

        Refresh();
    }

    #endregion

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _triggerList.Changed -= OnTriggerListChanged;
        _alertService.Changed -= AlertService_Changed;
        _alertQueue.PropertyChanged -= AlertQueue_PropertyChanged;
        _rows?.Dispose();
        _rows = null;
        _columns?.Dispose();
        _columns = null;
    }

    protected override async Task OnInitializing(CancellationToken cancellationToken = default)
    {
        await base.OnInitializing(cancellationToken);
        RestoreSearch();
        Refresh();
        RefreshAlerts();
    }

    protected override void OnRevitChanged(RevitEventType revitEventType)
    {
    }

    protected override void OnSearchChanged() => Rows.Refresh();

    /// <summary>Resets the saved view of the table to its defaults.</summary>
    protected override void OnResetView()
    {
        ResetViewState();
        _tableColumnsService.ResetView(TableColumnIds.Triggers);
        using (Rows.SuppressRefresh())
        {
            ResetSearch();
            _isResettingFilters = true;
            try
            {
                foreach (TriggerStateFilterViewModel filter in Filters.OfType<TriggerStateFilterViewModel>())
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

    private FilteredRowCollection<TriggerItemViewModel> Rows => _rows ??=
        new(
            [new SortDescription(nameof(TriggerItemViewModel.Name), ListSortDirection.Ascending)],
            IsRowVisible,
            OnFilterToggled,
            TableColumnIds.Triggers,
            [
                new(TableColumnKeys.IsActive, nameof(TriggerItemViewModel.IsActive)),
                new(TableColumnKeys.Name, nameof(TriggerItemViewModel.Name)),
                new(TableColumnKeys.When, nameof(TriggerItemViewModel.WhenText)),
                new(TableColumnKeys.Document, nameof(TriggerItemViewModel.DocumentText)),
                new(TableColumnKeys.Checks, nameof(TriggerItemViewModel.ChecksText)),
                new(TableColumnKeys.Report, nameof(TriggerItemViewModel.ReportText)),
            ],
            TableState);

    private bool IsRowVisible(TriggerItemViewModel item)
    {
        SearchMatchOptions options = SearchOptions.ToMatchOptions();
        bool matchesSearch = SearchTextMatcher.Contains(item.Name, SearchField, options)
            || SearchTextMatcher.Contains(item.WhenText, SearchField, options)
            || SearchTextMatcher.Contains(item.DocumentText, SearchField, options)
            || SearchTextMatcher.Contains(item.ChecksText, SearchField, options)
            || SearchTextMatcher.Contains(item.ReportText, SearchField, options);
        return matchesSearch && DiagnosticFilterMatcher.Matches(Filters, item);
    }

    private void OnFilterToggled(string group, IDiagnosticFilter<TriggerItemViewModel> filter)
    {
        if (_isResettingFilters) return;
        TableState.SetFilterActive(TableColumnIds.Triggers, group, filter.Key, filter.IsActive);
    }

    private void OnTriggerListChanged(object? sender, EventArgs args)
    {
        if (_suppressRefresh) return;
        _alertService.Show(new AlertRequest(
            "trigger-configuration-changed",
            AlertPlacement.Triggers,
            AlertSeverity.Info,
            GetLocalizedString("configurationChanged_title"),
            GetLocalizedString(
                "configurationChanged_message",
                DateTimeOffset.Now.ToString("g", CultureInfo.CurrentCulture))));
        Refresh();
    }

    private void AlertService_Changed(object? sender, EventArgs args) => RunOnDispatcher(RefreshAlerts);

    private void AlertQueue_PropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (!string.Equals(args.PropertyName, nameof(AlertQueueViewModel.CurrentAlert), StringComparison.Ordinal)) return;
        OnPropertyChanged(nameof(CurrentAlert));
        OnPropertyChanged(nameof(HasAlerts));
    }

    private void RefreshAlerts()
    {
        if (_disposed) return;
        _alertQueue.Refresh();
    }

    private void RunOnDispatcher(Action action)
    {
        if (_dispatcher.HasShutdownStarted) return;
        if (_dispatcher.CheckAccess()) action();
        else _ = _dispatcher.InvokeAsync(action);
    }

    private void Refresh()
    {
        if (_disposed) return;
        IReadOnlyList<ResolvedTrigger> triggers;
        try
        {
            triggers = _triggerList.GetConfiguredTriggers();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to read the trigger configuration list");
            return;
        }

        void Apply()
        {
            if (_disposed) return;
            List<TriggerItemViewModel> rows = triggers
                .Select(trigger => new TriggerItemViewModel(
                    trigger,
                    OnTriggerActiveChanged,
                    (item, cancellationToken) => OpenTriggerConfigAsync(
                        item, static (launcher, path) => launcher.Open(path), cancellationToken),
                    (item, cancellationToken) => OpenTriggerConfigAsync(
                        item, static (launcher, path) => launcher.OpenWith(path), cancellationToken),
                    (item, cancellationToken) => OpenTriggerConfigAsync(
                        item, static (launcher, path) => launcher.OpenInNotepad(path), cancellationToken),
                    (item, cancellationToken) => OpenTriggerConfigAsync(
                        item, static (launcher, path) => launcher.RevealInExplorer(path), cancellationToken)))
                .ToList();
            Triggers = new ObservableCollection<TriggerItemViewModel>(rows);
            IsEmpty = rows.Count == 0;
            RefreshFilters();
        }

        if (_dispatcher.CheckAccess()) Apply();
        else _ = _dispatcher.InvokeAsync(Apply);
    }

    private void RefreshFilters()
    {
        Dictionary<string, bool> current = Filters.ToDictionary(
            filter => filter.Key, filter => filter.IsActive, StringComparer.Ordinal);
        int activeCount = Triggers.Count(item => item.IsActive);
        int inactiveCount = Triggers.Count - activeCount;

        Filters =
        [
            new TriggerStateFilterViewModel(
                IsFilterActive(TriggerStateFilterViewModel.ActiveKey, current),
                value: true,
                activeCount),
            new TriggerStateFilterViewModel(
                IsFilterActive(TriggerStateFilterViewModel.InactiveKey, current),
                value: false,
                inactiveCount),
        ];
    }

    private bool IsFilterActive(string key, IReadOnlyDictionary<string, bool> current) =>
        current.TryGetValue(key, out bool isActive)
            ? isActive
            : TableState.IsFilterActive(TableColumnIds.Triggers, TableFilterGroups.TriggerState, key);

    private void OnTriggerActiveChanged(TriggerItemViewModel item, bool isActive)
    {
        if (_suppressRefresh) return;
        try
        {
            _suppressRefresh = true;
            _triggerList.SetTriggerActive(item.Name, isActive);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to persist the active state of trigger {TriggerName}", item.Name);
            _ = ShowErrorAsync(GetLocalizedString("setActiveFailed_message", item.Name, exception.Message));
        }
        finally
        {
            _suppressRefresh = false;
        }

        Refresh();
    }

    private Task OpenConfigAsync(
        Func<IShellLauncher, string, bool> launch, CancellationToken cancellationToken) =>
        OpenConfigFileAsync(_configurationPaths.TriggersConfigPath, ensureConfigurationFile: true, launch, cancellationToken);

    private Task OpenTriggerConfigAsync(
        TriggerItemViewModel item,
        Func<IShellLauncher, string, bool> launch,
        CancellationToken cancellationToken) =>
        OpenConfigFileAsync(item.ConfigurationPath, ensureConfigurationFile: false, launch, cancellationToken);

    private async Task OpenConfigFileAsync(
        string? path,
        bool ensureConfigurationFile,
        Func<IShellLauncher, string, bool> launch,
        CancellationToken cancellationToken)
    {
        if (path is null || string.IsNullOrWhiteSpace(path)) return;

        try
        {
            if (ensureConfigurationFile) _triggerList.EnsureConfigurationFile();
            launch(_shellLauncher, path);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to open the trigger configuration file");
            await _dialog.Show(
                new DialogRequest(GetLocalizedString("configurationFile_openFailed_message", exception.Message)),
                cancellationToken);
        }
    }

    private async Task ShowErrorAsync(string message)
    {
        try
        {
            await _dialog.Show(new DialogRequest(message));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to show a trigger-list error dialog");
        }
    }
}
