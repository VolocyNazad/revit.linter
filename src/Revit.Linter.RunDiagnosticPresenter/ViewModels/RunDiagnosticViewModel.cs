using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticReportPresenter.Interactions.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.ViewModels;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;
using Revit.Linter.RunDiagnosticPresenter.Abstractions;
using Toolkit.ValueStore.Abstractions;
using System.Diagnostics;

namespace Revit.Linter.RunDiagnosticPresenter.ViewModels;

/// <summary>
/// Coordinates diagnostic execution, persisted run options, and report presentation for the current document.
/// </summary>
[XamlConstructor]
[GenerateLocalizedProperties]
public sealed partial class RunDiagnosticViewModel : RevitInteractionViewModel, IDisposable
{
    private readonly IRevitContext _revitContext;
    private readonly IRevitIdlingScheduler _idlingScheduler;
    private readonly IDiagnosticService _diagnosticService;
    private readonly IDiagnosticCatalog _diagnosticCatalog;
    private readonly IDiagnosticReportPresenter _diagnosticReportPresenter;
    private readonly IDiagnosticReportPaneActivator _diagnosticReportPaneActivator;
    private readonly IUserInterfaceActivityStream _activityStream;
    private readonly IValueStore<RunDiagnosticSettings> _store;
    private readonly IDialog _dialog;
    private readonly IPreviewMode _previewMode;
    private readonly IPreviewFeaturesMode _previewFeaturesMode;
    private readonly IPreviewFeatures _previewFeatures;
    private readonly IConfirmationDialog _confirmationDialog;
    private readonly IDisposable _changeSubscription;
    private bool _applyingExternalChanges;
    private int _disposed;

    private const string PreviewRunWarningId = "preview-run-warning";

    /// <summary>
    /// Initializes the diagnostic-run view model and subscribes it to persisted setting changes.
    /// </summary>
    /// <param name="revitContext">Provides the current Revit document and application.</param>
    /// <param name="idlingScheduler">Schedules subscription work in a valid Revit API context.</param>
    /// <param name="revitEventSource">Publishes the Revit application events the view model reacts to.</param>
    /// <param name="diagnosticService">Executes registered diagnostics.</param>
    /// <param name="diagnosticCatalog">Provides the catalog snapshot that lists the enabled diagnostics.</param>
    /// <param name="diagnosticReportViewModel">Presents and refreshes diagnostic results.</param>
    /// <param name="diagnosticReportPaneActivator">Activates the pane that displays diagnostic results.</param>
    /// <param name="activityStream">Publishes completed UI workflow facts to optional observers.</param>
    /// <param name="store">Persists diagnostic-run settings.</param>
    /// <param name="dialog">Displays diagnostic execution failures.</param>
    /// <param name="previewMode">Tells whether the preview checks run.</param>
    /// <param name="previewFeaturesMode">Tells whether the preview features, such as the batch check, are available.</param>
    /// <param name="previewFeatures">Opens the windows of the preview features.</param>
    /// <param name="confirmationDialog">Asks the user to save or synchronize before the preview checks run.</param>
    public RunDiagnosticViewModel(
            IRevitContext revitContext, IRevitIdlingScheduler idlingScheduler, IRevitEventSource revitEventSource,
            IDiagnosticService diagnosticService,
            IDiagnosticCatalog diagnosticCatalog,
            IDiagnosticReportPresenter diagnosticReportViewModel,
            IDiagnosticReportPaneActivator diagnosticReportPaneActivator,
            IUserInterfaceActivityStream activityStream,
            IValueStore<RunDiagnosticSettings> store,
            IDialog dialog,
            IPreviewMode previewMode,
            IPreviewFeaturesMode previewFeaturesMode,
            IPreviewFeatures previewFeatures,
            IConfirmationDialog confirmationDialog) : base(revitEventSource)
    {
        _revitContext = revitContext;
        _idlingScheduler = idlingScheduler;
        _diagnosticService = diagnosticService;
        _diagnosticCatalog = diagnosticCatalog;
        _diagnosticReportPresenter = diagnosticReportViewModel;
        _diagnosticReportPaneActivator = diagnosticReportPaneActivator;
        _activityStream = activityStream;
        _store = store;
        _dialog = dialog;
        _previewMode = previewMode;
        _previewFeaturesMode = previewFeaturesMode;
        _previewFeatures = previewFeatures;
        _confirmationDialog = confirmationDialog;

        OnActiveViewMode = _store.CurrentValue.OnActiveViewMode;
        IsPaused = _store.CurrentValue.IsPaused;

        _changeSubscription = _store.OnChange(OnStoreValueChanged);
        _previewFeaturesMode.Changed += PreviewFeaturesMode_Changed;
    }

    private void OnStoreValueChanged(RunDiagnosticSettings settings)
    {
        _applyingExternalChanges = true;
        OnActiveViewMode = settings.OnActiveViewMode;
        IsPaused = settings.IsPaused;
        _applyingExternalChanges = false;
    }

    /// <summary>
    /// Gets the localized duration of the most recent diagnostic run.
    /// </summary>
    [ObservableProperty]
    public partial string DiagnosticTime { get; private set; } = string.Empty;

    /// <summary>
    /// Gets or sets whether diagnostics are restricted to the active view.
    /// </summary>
    [ObservableProperty]
    public partial bool OnActiveViewMode { get; set; } = false;
    partial void OnOnActiveViewModeChanged(bool value)
    {
        if (_applyingExternalChanges) return;
        _store.Update(s => s.OnActiveViewMode = value);
    }

    /// <summary>
    /// Gets or sets whether the report list keeps the rows it shows while the document changes.
    /// </summary>
    /// <remarks>
    /// The choice is stored with the other run options and restored on the next start. While the list is
    /// paused, a model change does not remove or check its rows; when the pause ends, the list follows
    /// only the changes made after it.
    /// </remarks>
    [ObservableProperty]
    public partial bool IsPaused { get; set; }
    partial void OnIsPausedChanged(bool value)
    {
        _diagnosticReportPresenter.SetDocumentChangesRefresh(!value);
        OnPropertyChanged(nameof(PauseToggleTitle));
        OnPropertyChanged(nameof(PauseToggleDescription));

        if (_applyingExternalChanges) return;
        _store.Update(s => s.IsPaused = value);
    }

    /// <summary>Gets the title of the pause button for the current state.</summary>
    public string PauseToggleTitle => IsPaused ? ResumeTitle : PauseTitle;

    /// <summary>Gets the description of the pause button for the current state.</summary>
    public string PauseToggleDescription => IsPaused ? ResumeDescription : PauseDescription;

    #region [RunDiagnostic] Command - Run diagnostics

    [RelayCommand(CanExecute = nameof(CanRunDiagnostic))]
    private async Task RunDiagnostic(CancellationToken cancellationToken = default)
    {
        Document? targetDocument = _revitContext.ActiveDocument;
        if (targetDocument is null) return;

        if (!await ConfirmPreviewRun(cancellationToken)) return;

        var stopwatch = Stopwatch.StartNew();

        bool onActiveView = OnActiveViewMode;
        DiagnosticServiceResult diagnosticResult = DiagnosticServiceResult.Success;

        // The command is raised by WPF, outside the Revit API context. Clearing the report restores an
        // active visualization, which needs a transaction, and Revit refuses to start one there. The whole
        // run therefore goes through the Idling scheduler: the visualization is restored first, so a run
        // limited to the active view sees the view as the user left it, and the diagnostics read the
        // model in a valid API context.
        await _idlingScheduler.RunAsync(_ =>
        {
            if (!targetDocument.IsValidObject) return;

            _diagnosticReportPaneActivator.Activate();

            View? targetView = onActiveView ? targetDocument.ActiveView : null;

            _diagnosticReportPresenter.Clear(targetDocument.Title);

            string[] enabledDiagnosticCodes = GetEnabledDiagnosticCodes();
            diagnosticResult = _diagnosticService.Execute(targetDocument, targetView);

            int findingCount = _diagnosticReportPresenter.Refresh(targetDocument.Title);
            _activityStream.Publish(new DiagnosticRunCompletedActivity(
                targetDocument.Title, diagnosticResult, findingCount, enabledDiagnosticCodes));
        }, cancellationToken);

        DiagnosticTime = GetLocalizedString("diagnosticDuration_text", stopwatch.Elapsed.TotalSeconds);
        stopwatch.Stop();

        if (diagnosticResult == DiagnosticServiceResult.Failed)
            await _dialog.Show(new DialogRequest(GetLocalizedString("diagnosticsFailed_message")), cancellationToken);
    }

    // Family documents are allowed: per-diagnostic document filters already encode applicability
    // (DOC002 runs only in families, most element diagnostics only in projects).
    private bool CanRunDiagnostic() => _revitContext.ActiveDocument is not null;

    /// <summary>Asks the user to save or synchronize the model before the preview checks run.</summary>
    /// <returns><see langword="true"/> when the run can start.</returns>
    private async Task<bool> ConfirmPreviewRun(CancellationToken cancellationToken)
    {
        if (!_previewMode.IsEnabled || !HasEnabledPreviewChecks()) return true;

        return await _confirmationDialog.Show(
            new ConfirmationDialogRequest(
                GetLocalizedString("previewRunWarning_message"),
                GetLocalizedString("previewRunWarning_run"),
                PreviewRunWarningId),
            cancellationToken);
    }

    private bool HasEnabledPreviewChecks()
    {
        using IDiagnosticCatalogSnapshotLease lease = _diagnosticCatalog.AcquireSnapshot();
        DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
        return snapshot.ElementDiagnostics.Any(registration =>
                   registration.Identity.IsPreview && registration.State.IsEnabled)
               || snapshot.DocumentDiagnostics.Any(registration =>
                   registration.Identity.IsPreview && registration.State.IsEnabled);
    }

    // The published run fact carries the enabled codes in catalog order so observers
    // can tell which diagnostics the run covered.
    private string[] GetEnabledDiagnosticCodes()
    {
        using IDiagnosticCatalogSnapshotLease lease = _diagnosticCatalog.AcquireSnapshot();
        DiagnosticCatalogSnapshot snapshot = lease.Snapshot;
        return snapshot.ElementDiagnostics
            .Where(registration => registration.State.IsEnabled)
            .Select(registration => registration.Identity.Code)
            .Concat(snapshot.DocumentDiagnostics
                .Where(registration => registration.State.IsEnabled)
                .Select(registration => registration.Identity.Code))
            .ToArray();
    }

    #endregion

    #region [BatchCheck] Command - Batch check of family files

    /// <summary>Gets whether the batch-check button is offered.</summary>
    /// <remarks>The batch check is a preview feature, so its button appears only while its mode is on.</remarks>
    public bool IsBatchCheckAvailable => _previewFeaturesMode.IsEnabled;

    /// <summary>Opens the window that checks the selected family files.</summary>
    [RelayCommand]
    private void OpenBatchCheck() => _previewFeatures.ShowBatchCheck();

    private void PreviewFeaturesMode_Changed(object? sender, EventArgs args)
        => OnPropertyChanged(nameof(IsBatchCheckAvailable));

    #endregion

    /// <inheritdoc />
    protected async override Task OnInitializing(CancellationToken cancellationToken = default)
    {
        await base.OnInitializing(cancellationToken);

        RunDiagnosticCommand.NotifyCanExecuteChanged();
    }
    /// <inheritdoc />
    protected async override Task OnDeinitializing(CancellationToken cancellationToken = default)
    {
        Dispose();
        await base.OnDeinitializing(cancellationToken);
    }

    /// <summary>
    /// Releases the settings subscription created in the constructor.
    /// </summary>
    /// <remarks>
    /// The view model is a singleton, so the dependency-injection container also disposes it when the add-in
    /// host shuts down. This keeps the constructor-owned subscription from outliving the host even though
    /// no view raises <c>DeinitializeCommand</c>.
    /// </remarks>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        _changeSubscription.Dispose();
        _previewFeaturesMode.Changed -= PreviewFeaturesMode_Changed;
    }

    /// <inheritdoc />
    protected override void OnRevitChanged(RevitEventType revitEventType)
    {
        RunDiagnosticCommand.NotifyCanExecuteChanged();
    }
}
