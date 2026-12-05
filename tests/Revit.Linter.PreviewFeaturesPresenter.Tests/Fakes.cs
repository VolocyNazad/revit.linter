using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.Presentation.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Models;
using Toolkit.ValueStore.Abstractions;

namespace Revit.Linter.PreviewFeaturesPresenter.Tests;

/// <summary>Stands in for the persisted preview-feature setting.</summary>
internal sealed class TestStore : IValueStore<PreviewFeaturesSettings>
{
    public PreviewFeaturesSettings CurrentValue { get; set; } = new();

    public IDisposable OnChange(Action<PreviewFeaturesSettings> listener) => new NoSubscription();

    public void Update(Action<PreviewFeaturesSettings> change) => change(CurrentValue);

    private sealed class NoSubscription : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

/// <summary>Stands in for the stored report-export settings.</summary>
internal sealed class TestReportExportSettingsStore(ReportExportSettings? settings = null)
    : IValueStore<ReportExportSettings>
{
    public ReportExportSettings CurrentValue { get; } = settings ?? new ReportExportSettings();

    public IDisposable OnChange(Action<ReportExportSettings> listener) => new NoSubscription();

    public void Update(Action<ReportExportSettings> change) => change(CurrentValue);

    private sealed class NoSubscription : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

/// <summary>Records the reports the product asked the shell to open.</summary>
internal sealed class FakeShellLauncher : IShellLauncher
{
    public List<string> OpenedReports { get; } = [];

    public bool Open(string path) => true;

    public bool OpenReport(string path)
    {
        OpenedReports.Add(path);
        return true;
    }

    public bool OpenFolder(string path) => true;

    public bool OpenWith(string path) => true;

    public bool OpenInNotepad(string path) => true;

    public bool RevealInExplorer(string path) => true;

    public bool OpenUrl(string url) => true;
}

/// <summary>Stands in for the preview-feature mode with an explicit state.</summary>
internal sealed class FakePreviewFeaturesMode(bool isEnabled) : IPreviewFeaturesMode
{
    public bool IsEnabled { get; private set; } = isEnabled;

    public event EventHandler? Changed;

    public void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Stands in for the preview-check mode, which only decides whether the warning is shown.</summary>
internal sealed class FakePreviewMode(bool isEnabled) : IPreviewMode
{
    public bool IsEnabled { get; private set; } = isEnabled;

    public event EventHandler? Changed;

    public void SetEnabled(bool enabled)
    {
        IsEnabled = enabled;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Returns the selected files and folders without a dialog.</summary>
internal sealed class FixedFamilyFileDialog(params string[] files) : IFamilyFileDialogService
{
    public string[] Folders { get; init; } = [];

    public IReadOnlyList<string> ShowOpenDialog(string title, string filter) => files;

    public IReadOnlyList<string> ShowFolderDialog(string title) => Folders;
}

/// <summary>Runs the batch updates on the calling thread, without a WPF message loop.</summary>
internal sealed class InlineDispatcher : IUiDispatcher
{
    public Task InvokeAsync(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}

/// <summary>Returns prepared results and reports each one as progress.</summary>
internal sealed class FakeRunner(
        IReadOnlyList<BatchCheckFileResult> results,
        Exception? failure = null) : IBatchCheckRunner
{
    public Task<IReadOnlyList<BatchCheckFileResult>> CheckAsync(
        IReadOnlyList<string> filePaths,
        IProgress<BatchCheckFileResult>? progress = null,
        CancellationToken cancellationToken = default)
    {
        foreach (BatchCheckFileResult result in results) progress?.Report(result);
        if (failure is not null) throw failure;

        return Task.FromResult(results);
    }
}

/// <summary>Records the report request and returns a completed export.</summary>
internal sealed class RecordingExportService : IDiagnosticReportExportService
{
    public DiagnosticReportExportRequest? Request { get; private set; }

    public DiagnosticReportExportResult Export(DiagnosticReportExportRequest request)
    {
        Request = request;
        return new DiagnosticReportExportResult(true, Path.Combine(Path.GetTempPath(), "report.html"), ".html");
    }
}

/// <summary>Answers the confirmation request with a fixed choice.</summary>
internal sealed class FakeConfirmationDialog(bool answer = true) : IConfirmationDialog
{
    public int ShowCount { get; private set; }

    public Task<bool> Show(ConfirmationDialogRequest request, CancellationToken cancellationToken = default)
    {
        ShowCount++;
        return Task.FromResult(answer);
    }
}

/// <summary>Records the informational dialogs instead of showing them.</summary>
internal sealed class FakeDialog : IDialog
{
    public List<object> Requests { get; } = [];

    public Task Show(DialogRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request.Content);
        return Task.CompletedTask;
    }

    public Task Show(object content, CancellationToken cancellationToken = default)
    {
        Requests.Add(content);
        return Task.CompletedTask;
    }
}

/// <summary>Provides no Revit objects; the report environment only needs plain version strings.</summary>
internal sealed class FakeReportEnvironment : IReportEnvironment
{
    public string RevitVersion => "2025";

    public string RevitBuild => "20250101_0000(x64)";

    public string AddInVersion => "1.0.0-test";
}

/// <summary>Publishes an empty catalog and no change events.</summary>
internal sealed class EmptyCatalog : IDiagnosticCatalog
{
#pragma warning disable CS0067 // The batch only reads the snapshot; nobody subscribes in these tests.
    public event EventHandler<DiagnosticCatalogChangedEventArgs>? Changed;
    public event EventHandler<DiagnosticCatalogRefreshFailedEventArgs>? RefreshFailed;
#pragma warning restore CS0067

    public IDiagnosticCatalogSnapshotLease AcquireSnapshot() => new EmptyLease();

    public void Refresh()
    {
    }

    private sealed class EmptyLease : IDiagnosticCatalogSnapshotLease
    {
        public long Version => 0;

        public DiagnosticCatalogSnapshot Snapshot { get; } = new([], []);

        public void Dispose()
        {
        }
    }
}
