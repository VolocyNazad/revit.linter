using Autodesk.Revit.DB;
using Microsoft.Extensions.Logging.Abstractions;
using Nice3point.TUnit.Revit;
using Nice3point.TUnit.Revit.Executors;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Models;
using Revit.Linter.PreviewFeaturesPresenter.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Services;
using Revit.Linter.Testing;
using TUnit.Core.Executors;

namespace Revit.Linter.PreviewFeaturesPresenter.RevitTests;

/// <summary>
/// Covers the Revit side of the batch check: a saved family is opened, checked and closed without a save,
/// and a file that cannot be opened becomes a failure finding instead of stopping the batch.
/// </summary>
public sealed class BatchCheckRunnerTests : RevitApiTest
{
    private const string FamilyName = "LinterBatchFamily";

    private string? _directory;
    private string? _familyPath;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateFamilyFile()
    {
        _directory = Path.Combine(Path.GetTempPath(), nameof(BatchCheckRunnerTests), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _familyPath = Path.Combine(_directory, FamilyName + ".rfa");

        Document family = TestFamilyDocuments.OpenModelFamilyTemplate(Application);
        try
        {
            family.SaveAs(_familyPath);
        }
        finally
        {
            family.Close(false);
        }
    }

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void DeleteFamilyFile()
    {
        if (_directory is not null && Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Test]
    public async Task Saved_family_is_checked_and_closed_without_saving()
    {
        BatchCheckRunner runner = CreateRunner();
        string familyPath = _familyPath!;

        IReadOnlyList<BatchCheckFileResult> results = await runner.CheckAsync([familyPath]);

        await Assert.That(results.Count).IsEqualTo(1);
        BatchCheckFileResult result = results[0];
        await Assert.That(result.Status).IsEqualTo(BatchCheckFileStatus.Completed);
        await Assert.That(result.DocumentTitle).IsEqualTo(FamilyName);
        await Assert.That(result.Findings.Count).IsEqualTo(1);
        await Assert.That(result.Findings[0].Code).IsEqualTo("TEST001");
        await Assert.That(result.Findings[0].Message).IsEqualTo($"The family {FamilyName} was checked.");
        await Assert.That(File.Exists(familyPath)).IsTrue();
        await Assert.That(IsOpen(familyPath)).IsFalse();
    }

    [Test]
    public async Task An_unreadable_file_becomes_a_failure_finding()
    {
        BatchCheckRunner runner = CreateRunner();
        string missingPath = Path.Combine(_directory!, "Missing.rfa");

        IReadOnlyList<BatchCheckFileResult> results = await runner.CheckAsync([missingPath]);

        BatchCheckFileResult result = results[0];
        await Assert.That(result.Status).IsEqualTo(BatchCheckFileStatus.Failed);
        await Assert.That(result.Findings.Count).IsEqualTo(1);
        await Assert.That(result.Findings[0].Code).IsEqualTo(BatchCheckRunner.Code);
        await Assert.That(result.Findings[0].Severity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(string.IsNullOrWhiteSpace(result.ErrorDetail)).IsFalse();
    }

    [Test]
    public async Task An_open_file_is_left_to_the_user()
    {
        BatchCheckRunner runner = CreateRunner();
        string familyPath = _familyPath!;
        Document opened = Application.OpenDocumentFile(familyPath);
        try
        {
            IReadOnlyList<BatchCheckFileResult> results = await runner.CheckAsync([familyPath]);

            BatchCheckFileResult result = results[0];
            await Assert.That(result.Status).IsEqualTo(BatchCheckFileStatus.Skipped);
            await Assert.That(result.SkipReason).IsEqualTo(BatchCheckSkipReason.AlreadyOpen);
            await Assert.That(result.Findings.Count).IsEqualTo(1);
            await Assert.That(result.Findings[0].Severity).IsEqualTo(DiagnosticSeverity.Message);
            await Assert.That(IsOpen(familyPath)).IsTrue();
        }
        finally
        {
            if (opened.IsValidObject) opened.Close(false);
        }
    }

    [Test]
    public async Task A_file_whose_name_matches_another_open_document_is_left_to_the_user()
    {
        BatchCheckRunner runner = CreateRunner();
        string familyPath = _familyPath!;
        string copyDirectory = Path.Combine(_directory!, "Copy");
        Directory.CreateDirectory(copyDirectory);
        string copyPath = Path.Combine(copyDirectory, Path.GetFileName(familyPath));
        File.Copy(familyPath, copyPath);

        Document opened = Application.OpenDocumentFile(familyPath);
        try
        {
            IReadOnlyList<BatchCheckFileResult> results = await runner.CheckAsync([copyPath]);

            BatchCheckFileResult result = results[0];
            await Assert.That(result.Status).IsEqualTo(BatchCheckFileStatus.Skipped);
            await Assert.That(result.SkipReason).IsEqualTo(BatchCheckSkipReason.SameNameOpen);
            await Assert.That(result.Findings.Count).IsEqualTo(1);
            await Assert.That(result.Findings[0].Severity).IsEqualTo(DiagnosticSeverity.Message);
            await Assert.That(IsOpen(familyPath)).IsTrue();
            await Assert.That(IsOpen(copyPath)).IsFalse();
        }
        finally
        {
            if (opened.IsValidObject) opened.Close(false);
        }
    }

    [Test]
    public async Task A_file_that_is_not_a_family_is_refused_before_it_opens()
    {
        BatchCheckRunner runner = CreateRunner();
        string projectPath = Path.Combine(_directory!, "Model.rvt");
#pragma warning disable S6966 // The Revit tests target .NET Framework too, which has no asynchronous file write.
        File.WriteAllText(projectPath, "not a Revit model");
#pragma warning restore S6966

        IReadOnlyList<BatchCheckFileResult> results = await runner.CheckAsync([projectPath]);

        BatchCheckFileResult result = results[0];
        await Assert.That(result.Status).IsEqualTo(BatchCheckFileStatus.Skipped);
        await Assert.That(result.SkipReason).IsEqualTo(BatchCheckSkipReason.NotFamilyDocument);
        await Assert.That(result.Findings[0].Severity).IsEqualTo(DiagnosticSeverity.Message);
        await Assert.That(IsOpen(projectPath)).IsFalse();
    }

    // The test application is an instance member of the Revit test base, so these helpers stay instance methods.
#pragma warning disable S2325
    private BatchCheckRunner CreateRunner() => new(
        new ImmediateStepScheduler(),
        new TestDocumentHost(Application),
        new NoSuppression(),
        new SingleFindingService(),
        new EmptyCatalog(),
        NullLogger<BatchCheckRunner>.Instance);

    private sealed class NoSuppression : IDocumentEventSuppression
    {
        public bool IsActive => false;

        public IDisposable Suppress() => new Scope();

        private sealed class Scope : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private bool IsOpen(string path) => Application.Documents
        .Cast<Document>()
        .Any(document => string.Equals(document.PathName, path, StringComparison.OrdinalIgnoreCase));
#pragma warning restore S2325

    private sealed class TestDocumentHost(Autodesk.Revit.ApplicationServices.Application application) : IRevitDocumentHost
    {
        public Autodesk.Revit.ApplicationServices.Application Application => application;
    }

    /// <summary>Runs each scheduled step immediately; the test body already runs in a Revit API context.</summary>
    private sealed class ImmediateStepScheduler : IRevitStepScheduler
    {
        public Task RunAsync(Action action, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            action();
            return Task.CompletedTask;
        }
    }

    /// <summary>Reports one finding of the family document it is asked to check.</summary>
    private sealed class SingleFindingService : IDiagnosticService
    {
        public DiagnosticCollection Collect(Document document, View? view = null) => new(
            DiagnosticServiceResult.Success,
            [
                new DiagnosticReport(
                    "TEST001",
                    DiagnosticSeverity.Warning,
                    document,
                    new DiagnosticReportMessage(
                        "The family {name} was checked.", ("name", document.Title)),
                    document.OwnerFamily),
            ]);

        public DiagnosticServiceResult Execute(
            Document document, IEnumerable<ElementId> elementIds, View? view = null, bool includeDocumentDiagnostics = true)
            => DiagnosticServiceResult.Success;

        public DiagnosticServiceResult Execute(Document document, View? view = null)
            => DiagnosticServiceResult.Success;

        public DiagnosticServiceResult ExecuteDocumentDiagnostics(Document document)
            => DiagnosticServiceResult.Success;

        public IDiagnosticRun CreateRun(Document document, View? view = null)
            => throw new NotSupportedException("The batch check only collects findings.");
    }

    private sealed class EmptyCatalog : IDiagnosticCatalog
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
}
