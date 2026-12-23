using Autodesk.Revit.DB;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticReportPresenter.Interactions.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.ElementChangesProvider.Abstractions.Models;
using Revit.Linter.ElementChangesProvider.Abstractions.Services;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.ViewModels;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;
using Revit.Linter.RunDiagnosticPresenter.Abstractions;
using Toolkit.ValueStore.Abstractions;
using System.Diagnostics;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

namespace Revit.Linter.RunDiagnosticPresenter.ViewModels;

/// <summary>
/// Coordinates diagnostic execution, persisted run options, and report presentation for the current document.
/// </summary>
[GenerateLocalizedProperties]
public sealed partial class RunDiagnosticViewModel : RevitInteractionViewModel, IDisposable
{
    private readonly IRevitContext _revitContext;
    private readonly IRevitIdlingScheduler _idlingScheduler;
    private readonly IDiagnosticService _diagnosticService;
    private readonly IDiagnosticRunGate _runGate;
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
    private readonly IRunProgressPresenter _runProgressPresenter;
    private readonly IElementChangesReceiver _elementChangesReceiver;
    private readonly ILogger<RunDiagnosticViewModel> _logger;
    private readonly IDisposable _changeSubscription;
    private bool _applyingExternalChanges;
    private int _disposed;

    private const string PreviewRunWarningId = "preview-run-warning";

    // A short run should not flash a window, so the progress appears only when the run is still going.
    private static readonly TimeSpan ProgressWindowDelay = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Initializes the diagnostic-run view model and subscribes it to persisted setting changes.
    /// </summary>
    /// <param name="revitContext">Provides the current Revit document and application.</param>
    /// <param name="idlingScheduler">Schedules subscription work in a valid Revit API context.</param>
    /// <param name="revitEventSource">Publishes the Revit application events the view model reacts to.</param>
    /// <param name="diagnosticService">Executes registered diagnostics.</param>
    /// <param name="runGate">Keeps triggered runs queued while this run is active.</param>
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
    /// <param name="runProgressPresenter">Shows the progress of a run and turns its stop button into a stop request.</param>
    /// <param name="elementChangesReceiver">Reports model changes that stop a run between its steps.</param>
    /// <param name="logger">Records a run that stops unexpectedly.</param>
    public RunDiagnosticViewModel(
            IRevitContext revitContext, IRevitIdlingScheduler idlingScheduler, IRevitEventSource revitEventSource,
            IDiagnosticService diagnosticService,
            IDiagnosticRunGate runGate,
            IDiagnosticCatalog diagnosticCatalog,
            IDiagnosticReportPresenter diagnosticReportViewModel,
            IDiagnosticReportPaneActivator diagnosticReportPaneActivator,
            IUserInterfaceActivityStream activityStream,
            IValueStore<RunDiagnosticSettings> store,
            IDialog dialog,
            IPreviewMode previewMode,
            IPreviewFeaturesMode previewFeaturesMode,
            IPreviewFeatures previewFeatures,
            IConfirmationDialog confirmationDialog,
            IRunProgressPresenter runProgressPresenter,
            IElementChangesReceiver elementChangesReceiver,
            ILogger<RunDiagnosticViewModel> logger) : base(revitEventSource)
    {
        _revitContext = revitContext;
        _idlingScheduler = idlingScheduler;
        _diagnosticService = diagnosticService;
        _runGate = runGate;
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
        _runProgressPresenter = runProgressPresenter;
        _elementChangesReceiver = elementChangesReceiver;
        _logger = logger;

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

        using IDisposable runLease = _runGate.Enter();
        var stopwatch = Stopwatch.StartNew();
        bool onActiveView = OnActiveViewMode;
        string[] enabledDiagnosticCodes = GetEnabledDiagnosticCodes();
        DiagnosticServiceResult diagnosticResult = DiagnosticServiceResult.Success;
        IDiagnosticRun? run = null;
        bool completed = false;
        bool modelChanged = false;

        using IRunProgress progress = _runProgressPresenter.Begin(targetDocument.Title);
        using CancellationTokenSource linkedCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, progress.CancellationToken);
        CancellationToken token = linkedCancellation.Token;
        var progressReporter = new RunProgressReporter(progress, ProgressWindowDelay);

        try
        {
            // The command is raised by WPF, outside the Revit API context. Clearing the report restores an
            // active visualization, which needs a transaction, and Revit refuses to start one there. The
            // preparation therefore goes through the Idling scheduler: the visualization is restored first,
            // so a run limited to the active view sees the view as the user left it.
            await _idlingScheduler.RunAsync(_ =>
            {
                if (!targetDocument.IsValidObject) return;

                _diagnosticReportPaneActivator.Activate();
                View? targetView = onActiveView ? targetDocument.ActiveView : null;
                _diagnosticReportPresenter.Clear(targetDocument.Title);
                run = _diagnosticService.CreateRun(targetDocument, targetView);
            }, token);

            // One idle step per diagnostic keeps Revit responsive, lets the progress window repaint and
            // leaves the check that is running untouched when the user stops the run.
            void OnElementChanges(object? sender, ElementChangesSentEventArgs args)
            {
                if (ReferenceEquals(args.Changes.Document, targetDocument)) modelChanged = true;
            }

            // A model change between steps would make the remaining checks read another model than the
            // finished ones, so an edit stops the run in the same soft way as the stop button.
            _elementChangesReceiver.Sent += OnElementChanges;
            try
            {
                while (run is { IsCompleted: false } activeRun)
                {
                    if (token.IsCancellationRequested || modelChanged) break;

                    if (!progress.IsVisible && stopwatch.Elapsed >= ProgressWindowDelay) progress.Show();
                    progress.Update(activeRun.Progress);
                    await _idlingScheduler.RunAsync(
                        _ => activeRun.ExecuteNextStep(token, progressReporter), token);
                }
            }
            finally
            {
                _elementChangesReceiver.Sent -= OnElementChanges;
            }

            if (run is not null) progress.Update(run.Progress);
            completed = run is { IsCompleted: true };
        }
        catch (OperationCanceledException)
        {
            // The user stopped the run; the checks that finished are still refreshed and reported.
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception, "The diagnostic run of {DocumentTitle} stopped unexpectedly", targetDocument.Title);
            diagnosticResult = DiagnosticServiceResult.Failed;
        }
        finally
        {
            // The final step runs without the stop token: a stopped run still refreshes the report with the
            // findings it published and releases the catalog snapshot.
            try
            {
                await _idlingScheduler.RunAsync(_ =>
                {
                    int findingCount = run is not null && targetDocument.IsValidObject
                        ? _diagnosticReportPresenter.Refresh(targetDocument.Title)
                        : 0;
                    if (completed && run is not null)
                        _activityStream.Publish(new DiagnosticRunCompletedActivity(
                            targetDocument.Title, run.Result, findingCount, enabledDiagnosticCodes));
                    run?.Dispose();
                }, CancellationToken.None);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception, "The report of {DocumentTitle} was not refreshed", targetDocument.Title);
                run?.Dispose();
            }
            finally
            {
                progress.Dispose();
            }
        }

        diagnosticResult = completed && run is not null ? run.Result : diagnosticResult;
        DiagnosticTime = GetLocalizedString("diagnosticDuration_text", stopwatch.Elapsed.TotalSeconds);
        stopwatch.Stop();

        if (completed && diagnosticResult == DiagnosticServiceResult.Failed)
            await _dialog.Show(new DialogRequest(GetLocalizedString("diagnosticsFailed_message")), cancellationToken);
        else if (modelChanged && !completed)
            await _dialog.Show(new DialogRequest(GetLocalizedString("modelChanged_message")), cancellationToken);
    }

    // Family documents are allowed: per-diagnostic document filters already encode applicability
    // (DOC002 runs only in families, most element diagnostics only in projects).
    private bool CanRunDiagnostic() => _revitContext.ActiveDocument is not null;

    /// <summary>Asks the user to save or synchronize the model before the preview checks run.</summary>
    /// <returns><see langword="true"/> when the run can start.</returns>
    private async Task<bool> ConfirmPreviewRun(CancellationToken cancellationToken)
    {
        if (!_previewMode.IsEnabled || !_diagnosticCatalog.HasEnabledPreviewChecks()) return true;

        return await _confirmationDialog.Show(
            new ConfirmationDialogRequest(
                GetLocalizedString("previewRunWarning_message"),
                GetLocalizedString("previewRunWarning_run"),
                PreviewRunWarningId),
            cancellationToken);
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

    /// <summary>Gets whether the batch-check button is offered.</summary>
    /// <remarks>The batch check is a preview feature, so its button appears only while its mode is on.</remarks>
    public bool IsBatchCheckAvailable => _previewFeaturesMode.IsEnabled;

    #region [OpenBatchCheck] Command - Batch check of family files

    /// <summary>Opens the window that checks the selected family files.</summary>
    [RelayCommand]
    private void OpenBatchCheck() => _previewFeatures.ShowBatchCheck();

    #endregion

    private void PreviewFeaturesMode_Changed(object? sender, EventArgs args)
        => OnPropertyChanged(nameof(IsBatchCheckAvailable));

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

    // The progress window lives on its own thread, so an update from the Revit thread may be posted to it
    // while the collision check is still running. Showing it here, rather than only before a step starts,
    // covers the first long step: its own check begins before the run reaches the usual show check.
    private sealed class RunProgressReporter(IRunProgress progress, TimeSpan showDelay)
        : IProgress<DiagnosticRunProgress>
    {
        private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
        private bool _showRequested;

        public void Report(DiagnosticRunProgress value)
        {
            if (!_showRequested && !progress.IsVisible && _stopwatch.Elapsed >= showDelay)
            {
                _showRequested = true;
                progress.Show();
            }

            progress.Update(value);
        }
    }
}
