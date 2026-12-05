using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Services;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.PreviewFeaturesPresenter.ViewModels;

/// <summary>Runs the batch check of family files and builds the report it ends with.</summary>
/// <remarks>
/// The window opens with no sources: the user adds family files or folders, then starts the batch. The modeless
/// window stays usable while Revit works, shows progress, and offers to save one report when the batch ends.
/// Nothing is written to the checked files: the batch opens each document in memory and closes it without a save.
/// </remarks>
[GenerateLocalizedProperties]
internal sealed partial class BatchCheckViewModel : ObservableObject, IDisposable
{
    private const string PreviewRunWarningId = "batch-preview-run-warning";

    private readonly IPreviewFeaturesMode _previewFeaturesMode;
    private readonly IPreviewMode _previewMode;
    private readonly IBatchCheckRunner _runner;
    private readonly IFamilyFileDialogService _fileDialog;
    private readonly IDiagnosticReportExportService _exportService;
    private readonly IShellLauncher _shellLauncher;
    private readonly IValueStore<ReportExportSettings> _reportExportSettings;
    private readonly IDiagnosticCatalog _diagnosticCatalog;
    private readonly IConfirmationDialog _confirmationDialog;
    private readonly IReportEnvironment _reportEnvironment;
    private readonly IDialog _dialog;
    private readonly IUiDispatcher _dispatcher;
    private readonly ILogger<BatchCheckViewModel> _logger;
    private CancellationTokenSource? _cancellation;
    private int _disposed;
    private bool _stopped;
    private bool _hasStarted;
    private int _folderCount;

    /// <summary>Initializes the batch-check view model.</summary>
    /// <param name="previewFeaturesMode">Tells whether the preview features may run.</param>
    /// <param name="previewMode">Tells whether the preview checks may run, so the user is warned about them.</param>
    /// <param name="runner">Opens, checks and closes the selected files.</param>
    /// <param name="fileDialog">Asks the user for the family files and folders.</param>
    /// <param name="exportService">Writes the report file at the end.</param>
    /// <param name="shellLauncher">Opens the saved report when the user asked for that.</param>
    /// <param name="reportExportSettings">Tells whether the saved report opens at once.</param>
    /// <param name="diagnosticCatalog">Lists the enabled checks, so the preview warning is shown only when needed.</param>
    /// <param name="confirmationDialog">Asks the user to continue when preview checks are enabled.</param>
    /// <param name="reportEnvironment">Supplies the Revit and add-in versions recorded in the report.</param>
    /// <param name="dialog">Reports a batch that stopped unexpectedly.</param>
    /// <param name="dispatcher">Moves the Revit step results to the user-interface thread.</param>
    /// <param name="logger">Records a batch that stopped unexpectedly.</param>
    public BatchCheckViewModel(
        IPreviewFeaturesMode previewFeaturesMode,
        IPreviewMode previewMode,
        IBatchCheckRunner runner,
        IFamilyFileDialogService fileDialog,
        IDiagnosticReportExportService exportService,
        IShellLauncher shellLauncher,
        IValueStore<ReportExportSettings> reportExportSettings,
        IDiagnosticCatalog diagnosticCatalog,
        IConfirmationDialog confirmationDialog,
        IReportEnvironment reportEnvironment,
        IDialog dialog,
        IUiDispatcher dispatcher,
        ILogger<BatchCheckViewModel> logger)
    {
        _previewFeaturesMode = previewFeaturesMode;
        _previewMode = previewMode;
        _runner = runner;
        _fileDialog = fileDialog;
        _exportService = exportService;
        _shellLauncher = shellLauncher;
        _reportExportSettings = reportExportSettings;
        _diagnosticCatalog = diagnosticCatalog;
        _confirmationDialog = confirmationDialog;
        _reportEnvironment = reportEnvironment;
        _dialog = dialog;
        _dispatcher = dispatcher;
        _logger = logger;
        Files.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasFiles));
            SaveReportCommand.NotifyCanExecuteChanged();
            OnSelectionStateChanged();
        };
        ProgressText = GetLocalizedString("progress_line", 0, 0);
    }

    /// <summary>Raised when the window should close, for example after the user declined the run.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets the selected files and their progress.</summary>
    public ObservableCollection<BatchCheckFileViewModel> Files { get; } = [];

    /// <summary>Gets whether at least one file is selected.</summary>
    public bool HasFiles => Files.Count > 0;

    /// <summary>Gets whether the batch has started; after that the sources stay as they are.</summary>
    public bool HasStarted => _hasStarted;

    /// <summary>Gets or sets whether a folder is being read.</summary>
    [ObservableProperty]
    public partial bool IsSelecting { get; set; }
    partial void OnIsSelectingChanged(bool value) => OnSelectionStateChanged();

    /// <summary>Gets or sets whether a folder brings its subfolders to the batch.</summary>
    [ObservableProperty]
    public partial bool IncludeSubfolders { get; set; }

    /// <summary>Gets or sets the line that counts the selected files and folders.</summary>
    [ObservableProperty]
    public partial string SourcesText { get; set; } = string.Empty;

    /// <summary>Gets whether the user can add sources now.</summary>
    public bool CanSelect => !IsRunning && !_hasStarted && !IsSelecting;

    /// <summary>Gets whether the user can start the batch now.</summary>
    public bool CanStart => CanSelect && Files.Count > 0;

    /// <summary>Gets or sets how many files are done.</summary>
    [ObservableProperty]
    public partial string ProgressText { get; set; }

    /// <summary>Gets or sets the line that sums up the finished batch.</summary>
    [ObservableProperty]
    public partial string SummaryText { get; set; } = string.Empty;

    /// <summary>Gets or sets the outcome of the last report export.</summary>
    [ObservableProperty]
    public partial string ExportText { get; set; } = string.Empty;

    /// <summary>Gets or sets whether the batch is running.</summary>
    [ObservableProperty]
    public partial bool IsRunning { get; set; }
    partial void OnIsRunningChanged(bool value)
    {
        OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(CanSaveReport));
        CancelCommand.NotifyCanExecuteChanged();
        SaveReportCommand.NotifyCanExecuteChanged();
        OnSelectionStateChanged();
    }

    /// <summary>Gets or sets whether the user asked to stop the batch.</summary>
    [ObservableProperty]
    public partial bool IsCancelRequested { get; set; }
    partial void OnIsCancelRequestedChanged(bool value) => OnPropertyChanged(nameof(CanCancel));

    /// <summary>Gets whether the user can stop the batch now.</summary>
    public bool CanCancel => IsRunning && !IsCancelRequested;

    /// <summary>Gets whether the report can be saved now.</summary>
    public bool CanSaveReport => !IsRunning && Files.Any(file => file.Result is not null);

    /// <summary>Asks the user for the family files to add to the batch.</summary>
    [RelayCommand(CanExecute = nameof(CanSelect))]
    private void AddFiles()
    {
        IReadOnlyList<string> filePaths = _fileDialog.ShowOpenDialog(OpenDialogTitle, OpenDialogFilter);
        if (filePaths.Count > 0) AddFiles(filePaths);
    }

    private int AddFiles(IEnumerable<string> filePaths)
    {
        int added = 0;
        foreach (string filePath in filePaths)
        {
            string path = NormalizePath(filePath);
            if (path.Length == 0) continue;
            if (Files.Any(file => string.Equals(file.FilePath, path, StringComparison.OrdinalIgnoreCase))) continue;

            Files.Add(new BatchCheckFileViewModel(path)
            {
                Status = BatchCheckFileStatus.Pending,
                StatusText = StatusPending,
            });
            added++;
        }

        if (added > 0)
        {
            UpdateDisplayNames();
            UpdateProgress();
            UpdateSources();
        }

        return added;
    }

    private void UpdateDisplayNames()
    {
        Dictionary<string, int> counts = Files
            .GroupBy(file => file.FileName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
        foreach (BatchCheckFileViewModel file in Files)
        {
            if (counts[file.FileName] == 1)
            {
                file.DisplayName = file.FileName;
                continue;
            }

            string folder = Path.GetFileName(Path.GetDirectoryName(file.FilePath) ?? string.Empty);
            file.DisplayName = string.IsNullOrEmpty(folder)
                ? file.FilePath
                : Path.Combine(folder, file.FileName);
        }
    }

    /// <summary>Asks the user for the family folders to add to the batch.</summary>
    [RelayCommand(CanExecute = nameof(CanSelect))]
    private async Task AddFolder()
    {
        IReadOnlyList<string> folders = _fileDialog.ShowFolderDialog(FolderDialogTitle);
        if (folders.Count == 0) return;

        IsSelecting = true;
        SummaryText = SearchingText;
        try
        {
            bool includeSubfolders = IncludeSubfolders;
            IReadOnlyList<string> files = await Task.Run(
                () => folders
                    .SelectMany(folder => FamilyFileCollector.Collect(folder, includeSubfolders))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
                CancellationToken.None);
            _folderCount += folders.Count;
            int added = AddFiles(files);
            if (files.Count == 0) SummaryText = NoFamiliesMessage;
            else if (added == 0) SummaryText = AlreadyAddedMessage;
            else SummaryText = GetLocalizedString("addedFiles_line", added);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to read the selected family folders");
            SummaryText = GetLocalizedString("folderFailed_message", exception.Message);
        }
        finally
        {
            IsSelecting = false;
            UpdateSources();
        }
    }

    /// <summary>Starts the batch with the sources selected so far.</summary>
    [RelayCommand(CanExecute = nameof(CanStart))]
    private Task Start() => RunAsync();

    private void OnSelectionStateChanged()
    {
        OnPropertyChanged(nameof(CanSelect));
        OnPropertyChanged(nameof(CanStart));
        AddFilesCommand.NotifyCanExecuteChanged();
        AddFolderCommand.NotifyCanExecuteChanged();
        StartCommand.NotifyCanExecuteChanged();
    }

    private void UpdateSources()
    {
        if (Files.Count == 0 && _folderCount == 0)
        {
            SourcesText = string.Empty;
            return;
        }

        SourcesText = GetLocalizedString("sources_line", Files.Count, _folderCount);
    }

    private static string NormalizePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return string.Empty;

        try
        {
            return Path.GetFullPath(filePath.Trim());
        }
        catch (Exception exception)
            when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return filePath.Trim();
        }
    }

    /// <summary>Checks the selected files and saves the report.</summary>
    /// <returns>A task that completes when the batch and the report are done.</returns>
    public async Task RunAsync()
    {
        if (!_previewFeaturesMode.IsEnabled || Files.Count == 0 || IsRunning || _hasStarted) return;

        if (!await ConfirmPreviewRunAsync()) return;

        _hasStarted = true;
        OnPropertyChanged(nameof(HasStarted));
        OnSelectionStateChanged();

        _cancellation = new CancellationTokenSource();
        IsRunning = true;
        IReadOnlyList<BatchCheckFileResult> results = [];
        Exception? failure = null;
        try
        {
            string[] filePaths = [.. Files.Select(file => file.FilePath)];
            results = await _runner.CheckAsync(filePaths, new DispatcherProgress(_dispatcher, Apply), _cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // The user stopped the batch; the files that finished are still reported.
        }
        catch (Exception exception)
        {
            failure = exception;
            _logger.LogError(exception, "The batch check stopped unexpectedly");
        }

        if (_stopped) return;
        await _dispatcher.InvokeAsync(() => CompleteRun(results, failure));
    }

    /// <summary>Stops the batch before the next file opens.</summary>
    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void Cancel()
    {
        IsCancelRequested = true;
        SummaryText = CancellingText;
        _cancellation?.Cancel();
    }

    /// <summary>Asks the user where to save the report of the batch.</summary>
    [RelayCommand(CanExecute = nameof(CanSaveReport))]
    private void SaveReport()
    {
        try
        {
            DiagnosticReportExportResult result = _exportService.Export(CreateExportRequest());
            ExportText = result is { Completed: true, FilePath: not null }
                ? GetLocalizedString("savedReport_text", result.FilePath)
                : NotSavedReportText;
            if (result is { Completed: true, FilePath: not null }
                && _reportExportSettings.CurrentValue.OpenAfterExport)
            {
                _shellLauncher.OpenReport(result.FilePath);
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to save the batch-check report");
            ExportText = NotSavedReportText;
            _ = _dialog.Show(
                new DialogRequest(GetLocalizedString("exportFailed_message", exception.Message)),
                CancellationToken.None);
        }
    }

    /// <summary>Closes the window.</summary>
    [RelayCommand]
    private void Close() => CloseRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Stops the batch when its window closes.</summary>
    public void Stop()
    {
        _stopped = true;
        _cancellation?.Cancel();
        _cancellation?.Dispose();
        _cancellation = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        Stop();
    }

    private async Task<bool> ConfirmPreviewRunAsync()
    {
        if (!_previewMode.IsEnabled || !HasEnabledPreviewChecks()) return true;

        return await _confirmationDialog.Show(
            new ConfirmationDialogRequest(PreviewWarningMessage, PreviewWarningCheck, PreviewRunWarningId),
            CancellationToken.None);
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

    private void CompleteRun(IReadOnlyList<BatchCheckFileResult> results, Exception? failure)
    {
        // The progress callbacks are queued on the dispatcher, so the returned results are applied once more;
        // applying a result twice keeps the row and the summary correct.
        foreach (BatchCheckFileResult result in results) Apply(result);

        IsRunning = false;

        if (failure is not null)
        {
            foreach (BatchCheckFileViewModel file in Files.Where(file => file.Status == BatchCheckFileStatus.Pending))
            {
                file.Status = BatchCheckFileStatus.Failed;
                file.StatusText = GetLocalizedString("status_failed", failure.Message);
            }

            UpdateProgress();
            SummaryText = GetLocalizedString("checkFailed_message", failure.Message);
            _ = _dialog.Show(new DialogRequest(SummaryText), CancellationToken.None);
            return;
        }

        foreach (BatchCheckFileViewModel file in Files.Where(file => file.Status == BatchCheckFileStatus.Pending))
        {
            file.Status = BatchCheckFileStatus.Skipped;
            file.StatusText = StatusSkippedCancelled;
        }

        UpdateProgress();
        BatchCheckFileResult[] completed = [.. Files.Select(file => file.Result).OfType<BatchCheckFileResult>()];
        int findingCount = completed
            .SelectMany(result => result.Findings)
            .Count(finding => !string.Equals(finding.Code, BatchCheckRunner.Code, StringComparison.Ordinal));
        int failedCount = completed.Count(result => result.Status == BatchCheckFileStatus.Failed);
        SummaryText = GetLocalizedString(
            "summary_line", completed.Length, Files.Count, findingCount, failedCount);

        if (completed.Length > 0) SaveReport();
    }

    private void Apply(BatchCheckFileResult result)
    {
        BatchCheckFileViewModel? file = Files.FirstOrDefault(item =>
            string.Equals(item.FilePath, result.FilePath, StringComparison.OrdinalIgnoreCase));
        if (file is null) return;

        file.Result = result;
        file.Status = result.Status;
        file.StatusText = Describe(result);
        file.FindingCount = result.Findings.Count;
        UpdateProgress();
    }

    private string Describe(BatchCheckFileResult result) => result.Status switch
    {
        BatchCheckFileStatus.Completed => GetLocalizedString("status_completed", result.Findings.Count),
        BatchCheckFileStatus.Skipped => result.SkipReason switch
        {
            BatchCheckSkipReason.AlreadyOpen => StatusSkippedAlreadyOpen,
            BatchCheckSkipReason.SameNameOpen => StatusSkippedSameName,
            BatchCheckSkipReason.NotFamilyDocument => StatusSkippedNotFamily,
            _ => StatusSkippedCancelled,
        },
        BatchCheckFileStatus.Failed => GetLocalizedString(
            "status_failed",
            result.ErrorDetail is { Length: > 0 } detail
                ? detail
                : BatchCheckLocalizations.GetString("unknownError_text")),
        _ => StatusPending,
    };

    private void UpdateProgress()
    {
        int done = Files.Count(file => file.Status != BatchCheckFileStatus.Pending);
        ProgressText = GetLocalizedString("progress_line", done, Files.Count);
    }

    private DiagnosticReportExportRequest CreateExportRequest()
    {
        DiagnosticReportExportLabels labels = new()
        {
            Culture = CultureInfo.CurrentCulture,
            UiCulture = CultureInfo.CurrentUICulture,
            SeverityHeader = ReportColumnSeverity,
            CodeHeader = ReportColumnCode,
            MessageHeader = ReportColumnMessage,
            DocumentHeader = ReportColumnDocument,
            CreatedHeader = ReportColumnCreated,
            TagsHeader = ReportColumnTags,
            ReportTitle = ReportTitle,
            GeneratedLabel = ReportGenerated,
            TotalLabel = ReportTotal,
            SummaryByCodeTitle = ReportSummaryByCode,
            CountHeader = ReportCount,
            DetailsTitle = ReportDetails,
            NoResultsText = ReportNoResults,
            ErrorText = DiagnosticSeverityLocalizations.GetString(DiagnosticSeverity.Error.ToString()),
            WarningText = DiagnosticSeverityLocalizations.GetString(DiagnosticSeverity.Warning.ToString()),
            MessageText = DiagnosticSeverityLocalizations.GetString(DiagnosticSeverity.Message.ToString()),
            AllDocumentsText = ReportAllDocuments,
            SearchLabel = ReportSearchLabel,
            SearchPlaceholder = ReportSearchPlaceholder,
            SeverityFilterLabel = ReportSeverityFilterLabel,
            CodeFilterLabel = ReportCodeFilterLabel,
            DocumentFilterLabel = ReportDocumentFilterLabel,
            TagFilterLabel = ReportTagFilterLabel,
            GroupByLabel = ReportGroupByLabel,
            GroupNoneText = ReportGroupNoneText,
            AllText = ReportAllText,
            ClearFiltersText = ReportClearFiltersText,
            ResetColumnWidthsText = ReportResetColumnWidthsText,
            FilteredCountFormat = ReportFilteredCountText
        };

        IReadOnlyList<DiagnosticReportExportItem> items = CreateExportItems();
        return new DiagnosticReportExportRequest(
            items,
            items.Count,
            ReportTargetTitle,
            null,
            [],
            [],
            labels,
            _reportEnvironment.RevitVersion,
            _reportEnvironment.RevitBuild,
            _reportEnvironment.AddInVersion,
            DateTimeOffset.Now);
    }

    private IReadOnlyList<DiagnosticReportExportItem> CreateExportItems()
    {
        BatchCheckFileResult[] results = [.. Files.Select(file => file.Result).OfType<BatchCheckFileResult>()];
        Dictionary<string, int> documentCounts = results
            .GroupBy(GetReportDocument, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        var items = new List<DiagnosticReportExportItem>();
        foreach (BatchCheckFileResult result in results)
        {
            string document = GetReportDocument(result);
            // Two families can carry the same name in different files; the path keeps their report rows apart.
            if (documentCounts[document] > 1) document = $"{document} ({result.FilePath})";

            foreach (BatchCheckFinding finding in result.Findings)
            {
                items.Add(new DiagnosticReportExportItem(
                    finding.Severity.ToString(),
                    DiagnosticSeverityLocalizations.GetString(finding.Severity.ToString()),
                    finding.Code,
                    finding.Message,
                    document,
                    new DateTimeOffset(finding.Created),
                    finding.IsObsolete,
                    finding.ObsoleteDescription,
                    finding.TargetElementId,
                    finding.DependencyElementIds,
                    finding.Tags));
            }
        }

        return items;
    }

    private static string GetReportDocument(BatchCheckFileResult result) =>
        string.IsNullOrWhiteSpace(result.DocumentTitle)
            ? Path.GetFileNameWithoutExtension(result.FilePath)
            : result.DocumentTitle;

    // The progress callback runs on the thread of the finished Revit step; the rows belong to the window.
    private sealed class DispatcherProgress(IUiDispatcher dispatcher, Action<BatchCheckFileResult> apply)
        : IProgress<BatchCheckFileResult>
    {
        public void Report(BatchCheckFileResult value)
        {
            try
            {
                _ = dispatcher.InvokeAsync(() => apply(value));
            }
            catch (Exception exception) when (exception is InvalidOperationException or TaskCanceledException)
            {
                // The window is already closed, so there is nothing left to show.
            }
        }
    }
}
