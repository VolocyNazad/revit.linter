using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;
using Revit.Linter.Diagnostic.Services;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;
using Revit.Linter.DiagnosticReportExporting.DI;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using Revit.Linter.DiagnosticTriggerConfiguration.Validation;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Services;
using Revit.Linter.Languages.Factories;

namespace Revit.Linter.DiagnosticTriggers.RevitTests;

public sealed class TriggerCoordinatorRevitTests : RevitApiTest
{
    private Document _document = null!;
    private string _directory = null!;

    [Before(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CreateDocument()
    {
        _document = Application.NewProjectDocument(UnitSystem.Metric);
        _directory = Path.Combine(
            Path.GetTempPath(), nameof(TriggerCoordinatorRevitTests), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
    }

    [After(Test)]
    [HookExecutor<RevitThreadExecutor>]
    public void CloseDocument()
    {
        _document?.Close(false);
        try
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // Best effort cleanup of a test directory.
        }
    }

    [Test]
    public async Task Configuration_service_compiles_document_formula_and_skips_broken_formula()
    {
        string path = WriteConfiguration("""
            version: 1
            defaults:
              checks: ["all"]
              report:
                - type: local
                  format: html
                  path: "%TEMP%/report.html"
            triggers:
              - name: "Project only"
                document: "!property('IsFamilyDocument')"
                when:
                  sources:
                    - type: documentSaved
              - name: "Broken"
                document: "this is not ("
                when:
                  sources:
                    - type: documentSaved
            """);
        using TriggerConfigurationService service = CreateConfigurationService(path);

        IReadOnlyList<CompiledTrigger> triggers = service.GetTriggers();

        await Assert.That(triggers.Count).IsEqualTo(1);
        CompiledTrigger trigger = triggers[0];
        await Assert.That(trigger.Name).IsEqualTo("Project only");
        await Assert.That(trigger.DocumentFilter).IsNotNull();
        await Assert.That(trigger.DocumentFilter!(_document)).IsTrue();
        await Assert.That(service.CurrentProblemDetails.Any(problem =>
            problem.TriggerName == "Broken"
            && problem.Code == TriggerProblemCode.SkippedInvalidDocumentFormula)).IsTrue();
        await Assert.That(service.CurrentProblems).Contains("Broken");
        await Assert.That(service.GetConfiguredTriggers().Select(item => item.Name)).IsEquivalentTo(["Project only", "Broken"]);
    }

    [Test]
    public async Task Exporter_writes_real_html_and_json_reports_with_findings()
    {
        ServiceCollection services = new();
        services.AddDiagnosticReportExportingCoreModule();
        using ServiceProvider provider = services.BuildServiceProvider();
        TriggerReportExporter exporter = new(
            new TriggerReportDestinationWriter(
                provider.GetRequiredService<IDiagnosticReportExportWriter>(),
                provider.GetRequiredService<IDiagnosticReportContentRenderer>(),
                new FakeReportTransport(),
                NullLogger<TriggerReportDestinationWriter>.Instance),
            new FakeApplicationEnvironment());
        string htmlPath = Path.Combine(_directory, "report.html");
        string jsonPath = Path.Combine(_directory, "report.json");
        CompiledTrigger trigger = new(
            "key",
            "Export",
            CompiledTriggerCondition.Group(TriggerWhenMode.Any, []),
            [],
            null,
            DiagnosticCheckSelector.Create(["all"]),
            false,
            TimeSpan.FromMinutes(1),
            [
                new CompiledTriggerReportDestination("local", "html", htmlPath),
                new CompiledTriggerReportDestination("local", "json", jsonPath),
            ]);
        DiagnosticCollection collection = new(
            DiagnosticServiceResult.Success,
            [
                new DiagnosticReport(
                    "TEST001",
                    DiagnosticSeverity.Warning,
                    _document,
                    new DiagnosticReportMessage("Finding in {doc}.", ("doc", _document.Title))),
            ]);

        exporter.Export(trigger, _document, collection, new Dictionary<string, IReadOnlyList<string>>(), DateTimeOffset.Now);

        await Assert.That(File.Exists(htmlPath)).IsTrue();
        await Assert.That(File.Exists(jsonPath)).IsTrue();
#if NET8_0_OR_GREATER
        string html = await File.ReadAllTextAsync(htmlPath);
#else
        string html = File.ReadAllText(htmlPath);
#endif
        await Assert.That(html.Contains("TEST001", StringComparison.Ordinal)).IsTrue();
        await Assert.That(html.Contains("Finding in", StringComparison.Ordinal)).IsTrue();
#if NET8_0_OR_GREATER
        string json = await File.ReadAllTextAsync(jsonPath);
#else
        string json = File.ReadAllText(jsonPath);
#endif
        await Assert.That(json.Contains("TEST001", StringComparison.Ordinal)).IsTrue();
    }

    [Test]
    public async Task Coordinator_respects_experimental_mode_and_waits_for_manual_run()
    {
        string path = WriteConfiguration(SavedTriggerConfiguration("Saved"));
        FakeDocumentProvider context = new(_document);
        QueuedIdlingScheduler scheduler = new();
        RecordingDiagnosticService diagnostics = new();
        RecordingReportWriter writer = new();
        FakePreviewFeaturesMode features = new(isEnabled: false);
        FakePreviewMode preview = new();
        FakePromptService prompt = new();
        DiagnosticRunGate gate = new();
        FakeLifecycleOccurrenceSource lifecycle = new();
        using TriggerConfigurationService configuration = CreateConfigurationService(path);
        using DiagnosticTriggerCoordinator coordinator = new(
            configuration,
            lifecycle,
            scheduler,
            context,
            diagnostics,
            new EmptyCatalog(),
            preview,
            features,
            gate,
            prompt,
            new TriggerReportExporter(
                new TriggerReportDestinationWriter(writer, new FakeReportContentRenderer(), new FakeReportTransport(), NullLogger<TriggerReportDestinationWriter>.Instance),
                new FakeApplicationEnvironment()),
            NullLogger<DiagnosticTriggerCoordinator>.Instance);
        coordinator.Start();
        scheduler.Pump();

        await RaiseSavedAsync(lifecycle, scheduler, _document);
        await Assert.That(diagnostics.CollectCount).IsEqualTo(0);

        features.SetEnabled(true);
        await PumpForAsync(scheduler, 150);
        await RaiseSavedAsync(lifecycle, scheduler, _document);
        await WaitForAsync(scheduler, () => diagnostics.CollectCount == 1);
        await Assert.That(writer.Requests.Count).IsEqualTo(1);

        using (gate.Enter())
        {
            await RaiseSavedAsync(lifecycle, scheduler, _document);
            await PumpForAsync(scheduler, 350);
            await Assert.That(diagnostics.CollectCount).IsEqualTo(1);
        }

        await WaitForAsync(scheduler, () => diagnostics.CollectCount == 2);

        features.SetEnabled(false);
        await PumpForAsync(scheduler, 150);
        await RaiseSavedAsync(lifecycle, scheduler, _document);
        await PumpForAsync(scheduler, 150);
        await Assert.That(diagnostics.CollectCount).IsEqualTo(2);
    }

    [Test]
    public async Task Closing_trigger_runs_synchronously_skips_on_demand_and_respects_the_gate()
    {
        string path = WriteConfiguration("""
            version: 1
            defaults:
              checks: ["all"]
              report:
                - type: local
                  path: "report.html"
            triggers:
              - name: "Closing"
                askBeforeRun: true
                when:
                  sources:
                    - type: documentClosing
            """);
        FakeDocumentProvider context = new(_document);
        QueuedIdlingScheduler scheduler = new();
        RecordingDiagnosticService diagnostics = new();
        RecordingReportWriter writer = new();
        FakePreviewFeaturesMode features = new(isEnabled: true);
        FakePromptService prompt = new();
        DiagnosticRunGate gate = new();
        FakeLifecycleOccurrenceSource lifecycle = new();
        using TriggerConfigurationService configuration = CreateConfigurationService(path);
        using DiagnosticTriggerCoordinator coordinator = new(
            configuration,
            lifecycle,
            scheduler,
            context,
            diagnostics,
            new EmptyCatalog(),
            new FakePreviewMode(),
            features,
            gate,
            prompt,
            new TriggerReportExporter(
                new TriggerReportDestinationWriter(writer, new FakeReportContentRenderer(), new FakeReportTransport(), NullLogger<TriggerReportDestinationWriter>.Instance),
                new FakeApplicationEnvironment()),
            NullLogger<DiagnosticTriggerCoordinator>.Instance);
        coordinator.Start();
        scheduler.Pump();
        prompt.ModalChoice = TriggerPromptChoice.Run;

        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Closing, _document.Title, DateTimeOffset.Now));

        await Assert.That(prompt.AskModalCount).IsEqualTo(1);
        await Assert.That(prompt.LastRequest!.AllowLater).IsFalse();
        await Assert.That(diagnostics.CollectCount).IsEqualTo(1);
        await Assert.That(diagnostics.LastSkipOnDemand).IsTrue();
        await Assert.That(writer.Requests.Count).IsEqualTo(1);

        using (gate.Enter())
        {
            lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Closing, _document.Title, DateTimeOffset.Now));
        }

        await Assert.That(diagnostics.CollectCount).IsEqualTo(1);
        await Assert.That(prompt.AskModalCount).IsEqualTo(1);
    }

    [Test]
    public async Task Prompt_timeout_cancels_the_prompt_and_asks_again_after_snooze()
    {
        string path = WriteConfiguration(SavedTriggerConfiguration("Prompt", askBeforeRun: true, snooze: "1s"));
        FakeDocumentProvider context = new(_document);
        QueuedIdlingScheduler scheduler = new();
        RecordingDiagnosticService diagnostics = new();
        RecordingReportWriter writer = new();
        FakePreviewFeaturesMode features = new(isEnabled: true);
        FakePromptService prompt = new();
        TaskCompletionSource<TriggerPromptChoice> firstPrompt = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int promptCalls = 0;
        prompt.Handler = (_, token) =>
        {
            int call = Interlocked.Increment(ref promptCalls);
            if (call == 1)
            {
                token.Register(() => firstPrompt.TrySetCanceled(token));
                return firstPrompt.Task;
            }

            return Task.FromResult(TriggerPromptChoice.Run);
        };
        FakeLifecycleOccurrenceSource lifecycle = new();
        using TriggerConfigurationService configuration = CreateConfigurationService(path);
        using DiagnosticTriggerCoordinator coordinator = new(
            configuration,
            lifecycle,
            scheduler,
            context,
            diagnostics,
            new EmptyCatalog(),
            new FakePreviewMode(),
            features,
            new DiagnosticRunGate(),
            prompt,
            new TriggerReportExporter(
                new TriggerReportDestinationWriter(writer, new FakeReportContentRenderer(), new FakeReportTransport(), NullLogger<TriggerReportDestinationWriter>.Instance),
                new FakeApplicationEnvironment()),
            NullLogger<DiagnosticTriggerCoordinator>.Instance);
        coordinator.Start();
        scheduler.Pump();

        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Saved, _document.Title, DateTimeOffset.Now));
        await WaitForAsync(scheduler, () => prompt.AskAsyncCount >= 1);
        await WaitForAsync(scheduler, () => firstPrompt.Task.IsCanceled, timeoutMs: 4000);
        await Assert.That(prompt.AskAsyncCount).IsEqualTo(1);
        await Assert.That(diagnostics.CollectCount).IsEqualTo(0);

        await WaitForAsync(scheduler, () => prompt.AskAsyncCount >= 2, timeoutMs: 4000);
        await WaitForAsync(scheduler, () => diagnostics.CollectCount == 1);
        await Assert.That(prompt.LastRequest!.AllowLater).IsTrue();
        await Assert.That(prompt.LastRequest.GetTriggerNames().Contains("Prompt")).IsTrue();
    }

    [Test]
    public async Task Two_prompts_for_the_same_document_are_combined_into_one()
    {
        string path = WriteConfiguration("""
            version: 1
            defaults:
              checks: ["all"]
              report:
                - type: local
                  path: "report.html"
            triggers:
              - name: "First prompt"
                askBeforeRun: true
                when:
                  sources:
                    - type: documentSaved
              - name: "Second prompt"
                askBeforeRun: true
                when:
                  sources:
                    - type: documentSaved
            """);
        FakeDocumentProvider context = new(_document);
        QueuedIdlingScheduler scheduler = new();
        RecordingDiagnosticService diagnostics = new();
        RecordingReportWriter writer = new();
        FakePreviewFeaturesMode features = new(isEnabled: true);
        FakePromptService prompt = new();
        FakeLifecycleOccurrenceSource lifecycle = new();
        using TriggerConfigurationService configuration = CreateConfigurationService(path);
        using DiagnosticTriggerCoordinator coordinator = new(
            configuration,
            lifecycle,
            scheduler,
            context,
            diagnostics,
            new EmptyCatalog(),
            new FakePreviewMode(),
            features,
            new DiagnosticRunGate(),
            prompt,
            new TriggerReportExporter(
                new TriggerReportDestinationWriter(writer, new FakeReportContentRenderer(), new FakeReportTransport(), NullLogger<TriggerReportDestinationWriter>.Instance),
                new FakeApplicationEnvironment()),
            NullLogger<DiagnosticTriggerCoordinator>.Instance);
        coordinator.Start();
        scheduler.Pump();

        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Saved, _document.Title, DateTimeOffset.Now));
        await WaitForAsync(scheduler, () => diagnostics.CollectCount == 2);
        await Assert.That(prompt.AskAsyncCount).IsEqualTo(1);
        IReadOnlyList<string> names = prompt.LastRequest!.GetTriggerNames();
        await Assert.That(names.Count).IsEqualTo(2);
        await Assert.That(names.Contains("First prompt")).IsTrue();
        await Assert.That(names.Contains("Second prompt")).IsTrue();
    }

    [Test]
    public async Task Closing_prompts_for_two_triggers_share_one_modal_prompt()
    {
        string path = WriteConfiguration("""
            version: 1
            defaults:
              checks: ["all"]
              report:
                - type: local
                  path: "report.html"
            triggers:
              - name: "Closing one"
                askBeforeRun: true
                when:
                  sources:
                    - type: documentClosing
              - name: "Closing two"
                askBeforeRun: true
                when:
                  sources:
                    - type: documentClosing
            """);
        FakeDocumentProvider context = new(_document);
        QueuedIdlingScheduler scheduler = new();
        RecordingDiagnosticService diagnostics = new();
        RecordingReportWriter writer = new();
        FakePreviewFeaturesMode features = new(isEnabled: true);
        FakePromptService prompt = new();
        FakeLifecycleOccurrenceSource lifecycle = new();
        using TriggerConfigurationService configuration = CreateConfigurationService(path);
        using DiagnosticTriggerCoordinator coordinator = new(
            configuration,
            lifecycle,
            scheduler,
            context,
            diagnostics,
            new EmptyCatalog(),
            new FakePreviewMode(),
            features,
            new DiagnosticRunGate(),
            prompt,
            new TriggerReportExporter(
                new TriggerReportDestinationWriter(writer, new FakeReportContentRenderer(), new FakeReportTransport(), NullLogger<TriggerReportDestinationWriter>.Instance),
                new FakeApplicationEnvironment()),
            NullLogger<DiagnosticTriggerCoordinator>.Instance);
        coordinator.Start();
        scheduler.Pump();
        prompt.ModalChoice = TriggerPromptChoice.Run;

        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Closing, _document.Title, DateTimeOffset.Now));

        await Assert.That(prompt.AskModalCount).IsEqualTo(1);
        await Assert.That(prompt.LastRequest!.AllowLater).IsFalse();
        IReadOnlyList<string> names = prompt.LastRequest.GetTriggerNames();
        await Assert.That(names.Count).IsEqualTo(2);
        await Assert.That(names.Contains("Closing one")).IsTrue();
        await Assert.That(names.Contains("Closing two")).IsTrue();
        await Assert.That(diagnostics.CollectCount).IsEqualTo(2);
    }

    [Test]
    public async Task Disabling_experimental_mode_cancels_an_active_prompt_and_drops_its_retry()
    {
        string path = WriteConfiguration(SavedTriggerConfiguration("Prompt", askBeforeRun: true, snooze: "1s"));
        FakeDocumentProvider context = new(_document);
        QueuedIdlingScheduler scheduler = new();
        RecordingDiagnosticService diagnostics = new();
        RecordingReportWriter writer = new();
        FakePreviewFeaturesMode features = new(isEnabled: true);
        FakePromptService prompt = new();
        TaskCompletionSource<TriggerPromptChoice> pendingPrompt =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        prompt.Handler = (_, token) =>
        {
            token.Register(() => pendingPrompt.TrySetCanceled(token));
            return pendingPrompt.Task;
        };
        FakeLifecycleOccurrenceSource lifecycle = new();
        using TriggerConfigurationService configuration = CreateConfigurationService(path);
        using DiagnosticTriggerCoordinator coordinator = new(
            configuration,
            lifecycle,
            scheduler,
            context,
            diagnostics,
            new EmptyCatalog(),
            new FakePreviewMode(),
            features,
            new DiagnosticRunGate(),
            prompt,
            new TriggerReportExporter(
                new TriggerReportDestinationWriter(writer, new FakeReportContentRenderer(), new FakeReportTransport(), NullLogger<TriggerReportDestinationWriter>.Instance),
                new FakeApplicationEnvironment()),
            NullLogger<DiagnosticTriggerCoordinator>.Instance);
        coordinator.Start();
        scheduler.Pump();

        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Saved, _document.Title, DateTimeOffset.Now));
        await WaitForAsync(scheduler, () => prompt.AskAsyncCount == 1);

        features.SetEnabled(false);
        await WaitForAsync(scheduler, () => pendingPrompt.Task.IsCanceled);
        await PumpForAsync(scheduler, 150);

        features.SetEnabled(true);
        await PumpForAsync(scheduler, 1300);
        await Assert.That(prompt.AskAsyncCount).IsEqualTo(1);
        await Assert.That(diagnostics.CollectCount).IsEqualTo(0);
    }

    [Test]
    public async Task Missed_time_trigger_is_deferred_until_a_document_opens()
    {
        string missedTime = DateTime.Now.AddMinutes(-1).ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
        string path = WriteConfiguration($"""
            version: 1
            defaults:
              checks: ["all"]
              report:
                - type: local
                  path: "report.html"
            triggers:
              - name: "Missed"
                when:
                  sources:
                    - type: time
                      timeOfDay: "{missedTime}"
                      runMissed: true
            """);
        FakeDocumentProvider context = new(document: null);
        QueuedIdlingScheduler scheduler = new();
        RecordingDiagnosticService diagnostics = new();
        RecordingReportWriter writer = new();
        FakeLifecycleOccurrenceSource lifecycle = new();
        using TriggerConfigurationService configuration = CreateConfigurationService(path);
        using DiagnosticTriggerCoordinator coordinator = new(
            configuration,
            lifecycle,
            scheduler,
            context,
            diagnostics,
            new EmptyCatalog(),
            new FakePreviewMode(),
            new FakePreviewFeaturesMode(isEnabled: true),
            new DiagnosticRunGate(),
            new FakePromptService(),
            new TriggerReportExporter(
                new TriggerReportDestinationWriter(writer, new FakeReportContentRenderer(), new FakeReportTransport(), NullLogger<TriggerReportDestinationWriter>.Instance),
                new FakeApplicationEnvironment()),
            NullLogger<DiagnosticTriggerCoordinator>.Instance);
        coordinator.Start();
        await PumpForAsync(scheduler, 300);
        await Assert.That(diagnostics.CollectCount).IsEqualTo(0);

        context.ActiveDocument = _document;
        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Opened, _document.Title, DateTimeOffset.Now));

        await WaitForAsync(scheduler, () => diagnostics.CollectCount == 1);
        await Assert.That(diagnostics.LastDocument).IsEqualTo(_document);
    }

    [Test]
    public async Task Saved_event_after_save_as_resolves_the_document_by_the_new_title()
    {
        string oldTitle = _document.Title;
        string newPath = Path.Combine(_directory, "RenamedProject.rvt");
        _document.SaveAs(newPath);
        string newTitle = _document.Title;
        await Assert.That(newTitle).IsNotEqualTo(oldTitle);

        string path = WriteConfiguration(SavedTriggerConfiguration("Saved"));
        FakeDocumentProvider context = new(_document);
        QueuedIdlingScheduler scheduler = new();
        RecordingDiagnosticService diagnostics = new();
        RecordingReportWriter writer = new();
        FakeLifecycleOccurrenceSource lifecycle = new();
        using TriggerConfigurationService configuration = CreateConfigurationService(path);
        using DiagnosticTriggerCoordinator coordinator = new(
            configuration,
            lifecycle,
            scheduler,
            context,
            diagnostics,
            new EmptyCatalog(),
            new FakePreviewMode(),
            new FakePreviewFeaturesMode(isEnabled: true),
            new DiagnosticRunGate(),
            new FakePromptService(),
            new TriggerReportExporter(
                new TriggerReportDestinationWriter(writer, new FakeReportContentRenderer(), new FakeReportTransport(), NullLogger<TriggerReportDestinationWriter>.Instance),
                new FakeApplicationEnvironment()),
            NullLogger<DiagnosticTriggerCoordinator>.Instance);
        coordinator.Start();
        scheduler.Pump();

        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Saved, oldTitle, DateTimeOffset.Now));
        await PumpForAsync(scheduler, 150);
        await Assert.That(diagnostics.CollectCount).IsEqualTo(0);

        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Saved, newTitle, DateTimeOffset.Now));
        await WaitForAsync(scheduler, () => diagnostics.CollectCount == 1);
        await Assert.That(diagnostics.LastDocument).IsEqualTo(_document);
    }

    private string WriteConfiguration(string content)
    {
        string path = Path.Combine(_directory, "triggers.config.yaml");
        File.WriteAllText(path, content);
        return path;
    }

    private static string SavedTriggerConfiguration(
        string name,
        bool askBeforeRun = false,
        string snooze = "15m") => $"""
        version: 1
        defaults:
          checks: ["all"]
          report:
            - type: local
              path: "report.html"
        triggers:
          - name: "{name}"
            askBeforeRun: {(askBeforeRun ? "true" : "false")}
            snooze: "{snooze}"
            when:
              sources:
                - type: documentSaved
        """;

    private static TriggerConfigurationService CreateConfigurationService(string path) =>
        new(
            path,
            new DocumentFilterFactory(NullLogger<DocumentFilterFactory>.Instance, new NoOpFormulaNotifier()),
            NullLogger<TriggerConfigurationService>.Instance);

    private static async Task RaiseSavedAsync(
        FakeLifecycleOccurrenceSource lifecycle, QueuedIdlingScheduler scheduler, Document document)
    {
        lifecycle.Raise(new DocumentLifecycleOccurrence(DocumentLifecycleOccurrenceType.Saved, document.Title, DateTimeOffset.Now));
        scheduler.Pump();
        await Task.Yield();
    }

    private static async Task WaitForAsync(
        QueuedIdlingScheduler scheduler, Func<bool> condition, int timeoutMs = 5000)
    {
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (DateTime.UtcNow < deadline)
        {
            scheduler.Pump();
            if (condition()) return;
            await Task.Delay(20);
        }

        scheduler.Pump();
        if (!condition()) throw new TimeoutException("The expected trigger state was not reached.");
    }

    private static async Task PumpForAsync(QueuedIdlingScheduler scheduler, int durationMs)
    {
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(durationMs);
        do
        {
            scheduler.Pump();
            await Task.Delay(20);
        }
        while (DateTime.UtcNow < deadline);

        scheduler.Pump();
    }

    private sealed class NoOpFormulaNotifier : IFormulaCompilationNotifier
    {
        public void Notify()
        {
        }
    }

    private sealed class FakeDocumentProvider(Document? document) : IDocumentProvider
    {
        public Document? ActiveDocument { get; set; } = document;

        public Document? FindDocument(string title) =>
            ActiveDocument is { IsValidObject: true } active
            && string.Equals(active.Title, title, StringComparison.Ordinal)
                ? active
                : null;
    }

    private sealed class FakeReportContentRenderer : IDiagnosticReportContentRenderer
    {
        public DiagnosticReportRenderedContent? Render(DiagnosticReportExportRequest request, string format) =>
            new(format, "text/plain", []);
    }

    private sealed class FakeReportTransport : ITriggerReportTransport
    {
        public Task SendAsync(TriggerReportUpload upload, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeApplicationEnvironment : IApplicationEnvironment
    {
        public string RevitVersion => "2025";
        public string RevitBuild => "test";
        public string AddInVersion => "1.0.0-test";
    }

    private sealed class QueuedIdlingScheduler : ITriggerContinuationScheduler
    {
        private readonly ConcurrentQueue<(Action Action, TaskCompletionSource<bool> Completion)> _queue = new();

        public Task RunAsync(Action action, CancellationToken cancellationToken = default)
        {
            TaskCompletionSource<bool> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Enqueue((action, completion));
            return completion.Task;
        }

        public void Pump()
        {
            while (_queue.TryDequeue(out (Action Action, TaskCompletionSource<bool> Completion) item))
            {
                try
                {
                    item.Action();
                    item.Completion.TrySetResult(true);
                }
                catch (Exception exception)
                {
                    item.Completion.TrySetException(exception);
                    throw;
                }
            }
        }
    }

    private sealed class FakeLifecycleOccurrenceSource : IDocumentLifecycleOccurrenceSource
    {
        public event Action<DocumentLifecycleOccurrence>? Occurred;

        public void Raise(DocumentLifecycleOccurrence lifecycleOccurrence) => Occurred?.Invoke(lifecycleOccurrence);
    }

    private sealed class FakePreviewMode : IPreviewMode
    {
#pragma warning disable CS0067 // The coordinator only reads IsEnabled from this mode.
        public event EventHandler? Changed;
#pragma warning restore CS0067
        public bool IsEnabled => false;

        public void SetEnabled(bool enabled)
        {
        }
    }

    private sealed class FakePreviewFeaturesMode(bool isEnabled) : IPreviewFeaturesMode
    {
        public bool IsEnabled { get; private set; } = isEnabled;
        public event EventHandler? Changed;

        public void SetEnabled(bool enabled)
        {
            IsEnabled = enabled;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class FakePromptService : ITriggerPromptService
    {
        public int AskAsyncCount;
        public int AskModalCount;
        public TriggerPromptRequest? LastRequest;
        public TriggerPromptChoice ModalChoice { get; set; } = TriggerPromptChoice.Run;
        public Func<TriggerPromptRequest, CancellationToken, Task<TriggerPromptChoice>>? Handler { get; set; }

        public Task<TriggerPromptChoice> AskAsync(
            TriggerPromptRequest request, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref AskAsyncCount);
            LastRequest = request;
            return Handler is null
                ? Task.FromResult(TriggerPromptChoice.Run)
                : Handler(request, cancellationToken);
        }

        public TriggerPromptChoice AskModal(TriggerPromptRequest request)
        {
            AskModalCount++;
            LastRequest = request;
            return ModalChoice;
        }
    }

    private sealed class RecordingDiagnosticService : IDiagnosticService
    {
        public int CollectCount;
        public Document? LastDocument;
        public bool LastSkipOnDemand;

        public DiagnosticCollection Collect(Document document, View? view = null) =>
            Collect(document, view, null, false);

        public DiagnosticCollection Collect(Document document, View? view, IReadOnlyCollection<string>? includedCodes) =>
            Collect(document, view, includedCodes, false);

        public DiagnosticCollection Collect(
            Document document, View? view, IReadOnlyCollection<string>? includedCodes, bool skipOnDemand)
        {
            Interlocked.Increment(ref CollectCount);
            LastDocument = document;
            _ = includedCodes;
            LastSkipOnDemand = skipOnDemand;
            return new DiagnosticCollection(
                DiagnosticServiceResult.Success,
                [
                    new DiagnosticReport(
                        "TEST001",
                        DiagnosticSeverity.Warning,
                        document,
                        new DiagnosticReportMessage("Finding in {doc}.", ("doc", document.Title))),
                ]);
        }

        public DiagnosticServiceResult Execute(Document document, IEnumerable<ElementId> elementIds, View? view = null, bool includeDocumentDiagnostics = true) =>
            DiagnosticServiceResult.Success;

        public DiagnosticServiceResult Execute(Document document, View? view = null) =>
            DiagnosticServiceResult.Success;

        public DiagnosticServiceResult ExecuteDocumentDiagnostics(Document document) =>
            DiagnosticServiceResult.Success;

        public IDiagnosticRun CreateRun(Document document, View? view = null) =>
            throw new NotSupportedException();
    }

    private sealed class RecordingReportWriter : IDiagnosticReportExportWriter
    {
        public List<DiagnosticReportExportRequest> Requests { get; } = [];
        public IReadOnlyList<IDiagnosticReportExporter> Exporters => [];

        public string SuggestFileName(DiagnosticReportExportRequest request) => "report";

        public DiagnosticReportExportResult Write(
            DiagnosticReportExportRequest request, string fileName, IDiagnosticReportExporter? exporter = null)
        {
            Requests.Add(request);
            return new DiagnosticReportExportResult(true, fileName, ".html");
        }
    }

    private sealed class EmptyCatalog : IDiagnosticCatalog
    {
#pragma warning disable CS0067 // The coordinator never subscribes to catalog events in these tests.
        public event EventHandler<DiagnosticCatalogChangedEventArgs>? Changed;
        public event EventHandler<DiagnosticCatalogRefreshFailedEventArgs>? RefreshFailed;
#pragma warning restore CS0067

        public IDiagnosticCatalogSnapshotLease AcquireSnapshot() => new Lease();

        public void Refresh()
        {
        }

        private sealed class Lease : IDiagnosticCatalogSnapshotLease
        {
            public long Version => 1;
            public DiagnosticCatalogSnapshot Snapshot { get; } = new([], []);
            public void Dispose()
            {
            }
        }
    }
}
