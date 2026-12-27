using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class DiagnosticRunTests : DiagnosticTestBase
{
    [Test]
    public async Task CreateRun_executes_one_diagnostic_per_step()
    {
        DocumentDiagnosticId firstId = CreateDocumentId("DOC-FIRST");
        DocumentDiagnostic first = new(firstId, DiagnosticFeedback.Valid);
        DocumentDiagnosticId secondId = CreateDocumentId("DOC-SECOND");
        DocumentDiagnostic second = new(secondId, DiagnosticFeedback.Valid);
        ReportSender sender = new();
        using ServiceProvider services = CreateServices(sender, documentDiagnostics:
            [CreateDocumentRegistration(firstId, first), CreateDocumentRegistration(secondId, second)]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();

        using IDiagnosticRun run = service.CreateRun(_document!);

        await Assert.That(run.Progress.TotalSteps).IsEqualTo(3);
        await Assert.That(run.Progress.TotalChecks).IsEqualTo(2);
        await Assert.That(run.Progress.NextDiagnosticCode).IsEqualTo("DOC-FIRST");

        run.ExecuteNextStep();
        await Assert.That(first.ExecutionCount).IsEqualTo(1);
        await Assert.That(second.ExecutionCount).IsEqualTo(0);
        await Assert.That(run.Progress.CompletedChecks).IsEqualTo(1);
        await Assert.That(run.Progress.NextDiagnosticCode).IsEqualTo("DOC-SECOND");

        run.ExecuteNextStep();
        await Assert.That(second.ExecutionCount).IsEqualTo(1);
        await Assert.That(run.Progress.NextDiagnosticCode).IsNull();
        await Assert.That(run.IsCompleted).IsFalse();

        run.ExecuteNextStep();
        await Assert.That(run.IsCompleted).IsTrue();
        await Assert.That(run.Result).IsEqualTo(DiagnosticServiceResult.Success);
    }

    [Test]
    public async Task Stopped_run_does_not_execute_the_remaining_diagnostics()
    {
        DocumentDiagnosticId firstId = CreateDocumentId("DOC-FIRST");
        DocumentDiagnostic first = new(firstId, DiagnosticFeedback.Valid);
        DocumentDiagnosticId secondId = CreateDocumentId("DOC-SECOND");
        DocumentDiagnostic second = new(secondId, DiagnosticFeedback.Valid);
        using ServiceProvider services = CreateServices(documentDiagnostics:
            [CreateDocumentRegistration(firstId, first), CreateDocumentRegistration(secondId, second)]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();

        IDiagnosticRun run = service.CreateRun(_document!);
        run.ExecuteNextStep();
        run.Dispose();

        await Assert.That(first.ExecutionCount).IsEqualTo(1);
        await Assert.That(second.ExecutionCount).IsEqualTo(0);
        await Assert.That(run.IsCompleted).IsFalse();
    }

    [Test]
    public async Task Stopped_run_keeps_the_findings_published_before_the_stop()
    {
        DocumentDiagnosticId firstId = CreateDocumentId("DOC-FIRST");
        DocumentDiagnostic first = new(firstId, new DiagnosticFeedback(DiagnosticVerdict.NotValid));
        DocumentDiagnosticId secondId = CreateDocumentId("DOC-SECOND");
        DocumentDiagnostic second = new(secondId, new DiagnosticFeedback(DiagnosticVerdict.NotValid));
        ReportSender sender = new();
        using ServiceProvider services = CreateServices(sender, documentDiagnostics:
            [CreateDocumentRegistration(firstId, first), CreateDocumentRegistration(secondId, second)]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();

        IDiagnosticRun run = service.CreateRun(_document!);
        run.ExecuteNextStep();
        run.Dispose();

        await Assert.That(sender.Reports.Count).IsEqualTo(1);
        await Assert.That(sender.Reports[0].Code).IsEqualTo("DOC-FIRST");
    }

    [Test]
    public async Task Collect_returns_the_findings_of_the_run()
    {
        DocumentDiagnosticId id = CreateDocumentId("DOC-COLLECT");
        DocumentDiagnostic diagnostic = new(id, new DiagnosticFeedback(DiagnosticVerdict.NotValid));
        using ServiceProvider services = CreateServices(documentDiagnostics:
            [CreateDocumentRegistration(id, diagnostic)]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();

        DiagnosticCollection collection = service.Collect(_document!);

        await Assert.That(collection.Result).IsEqualTo(DiagnosticServiceResult.Success);
        await Assert.That(collection.Reports.Count).IsEqualTo(1);
        await Assert.That(collection.Reports[0].Code).IsEqualTo("DOC-COLLECT");
    }

    [Test]
    public async Task Every_finding_of_an_element_is_published()
    {
        Element target = CreateLevel();
        ElementDiagnosticId id = CreateElementId("ELM-MULTI");
        var diagnostic = new MultipleFindingElementDiagnostic(id, target.Id);
        using ServiceProvider services = CreateServices(elementDiagnostics:
            [CreateElementRegistration(id, diagnostic)]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();

        DiagnosticCollection collection = service.Collect(_document!);

        await Assert.That(collection.Reports.Count).IsEqualTo(2);
        await Assert.That(collection.Reports.All(report => report.Code == id.Code)).IsTrue();
    }

    [Test]
    public async Task Cancelled_element_diagnostic_stops_the_run()
    {
        CreateLevel();
        using CancellationTokenSource cancellation = new();
        ElementDiagnosticId firstId = CreateElementId("ELM-CANCEL");
        CancellingElementDiagnostic first = new(firstId, cancellation);
        ElementDiagnosticId secondId = CreateElementId("ELM-AFTER");
        ElementDiagnostic second = new(secondId, DiagnosticFeedback.Valid);
        using ServiceProvider services = CreateServices(elementDiagnostics:
            [CreateElementRegistration(firstId, first), CreateElementRegistration(secondId, second)]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();
        using IDiagnosticRun run = service.CreateRun(_document!);

        run.ExecuteNextStep();
        Assert.Throws<System.OperationCanceledException>(() =>
        {
            _ = run.ExecuteNextStep(cancellation.Token);
        });

        await Assert.That(first.ExecutionCount).IsEqualTo(1);
        await Assert.That(second.ExecutionCount).IsEqualTo(0);
        await Assert.That(run.IsCompleted).IsFalse();
    }

    [Test]
    public async Task Cancelled_last_step_does_not_complete_the_run()
    {
        CreateLevel();
        using CancellationTokenSource cancellation = new();
        ElementDiagnosticId id = CreateElementId("ELM-LAST");
        CancellingElementDiagnostic diagnostic = new(id, cancellation);
        using ServiceProvider services = CreateServices(elementDiagnostics:
            [CreateElementRegistration(id, diagnostic)]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();
        using IDiagnosticRun run = service.CreateRun(_document!);

        // The only element step is also the last step of the run. The step index used to advance
        // before the step ran, so a stop there made the run look completed.
        run.ExecuteNextStep();
        Assert.Throws<System.OperationCanceledException>(() =>
        {
            _ = run.ExecuteNextStep(cancellation.Token);
        });

        await Assert.That(diagnostic.ExecutionCount).IsEqualTo(1);
        await Assert.That(run.IsCompleted).IsFalse();
    }

    [Test]
    public async Task Progress_fraction_includes_the_current_element_step()
    {
        DiagnosticRunProgress progress = new(CompletedSteps: 1, TotalSteps: 2, NextDiagnosticCode: "CLSN101",
            CurrentStepCompleted: 50, CurrentStepTotal: 100);

        await Assert.That(progress.Fraction).IsEqualTo(0.75);
        await Assert.That(progress.CurrentStepFraction).IsEqualTo(0.5);
    }

    [Test]
    public async Task Element_step_reports_progress_before_it_finishes()
    {
        CreateLevel();
        ElementDiagnosticId id = CreateElementId("ELM-PROGRESS");
        var diagnostic = new ElementDiagnostic(id, DiagnosticFeedback.Valid);
        using ServiceProvider services = CreateServices(elementDiagnostics:
            [CreateElementRegistration(id, diagnostic)]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();
        using IDiagnosticRun run = service.CreateRun(_document!);
        List<DiagnosticRunProgress> updates = [];
        var reporter = new ProgressReporter(updates.Add);

        run.ExecuteNextStep();
        run.ExecuteNextStep(default, reporter);

        await Assert.That(updates.Any(progress =>
            progress.CurrentStepTotal > 1
            && progress.CurrentStepCompleted == 1)).IsTrue();
    }

    private sealed class ProgressReporter(Action<DiagnosticRunProgress> report)
        : IProgress<DiagnosticRunProgress>
    {
        public void Report(DiagnosticRunProgress value) => report(value);
    }

    private sealed class MultipleFindingElementDiagnostic(
        ElementDiagnosticId identity, ElementId targetId) : IElementDiagnostic
    {
        public ElementDiagnosticId Identity { get; } = identity;

        public IReadOnlyList<DiagnosticFeedback> Execute(
            Document document, View? view, Element targetElement) =>
            targetElement.Id == targetId
                ? [new DiagnosticFeedback(DiagnosticVerdict.NotValid),
                   new DiagnosticFeedback(DiagnosticVerdict.NotValid)]
                : DiagnosticFeedbacks.Valid;
    }

    private sealed class CancellingElementDiagnostic(
        ElementDiagnosticId identity, CancellationTokenSource cancellation)
        : IElementDiagnostic, ICancellableElementDiagnostic
    {
        public ElementDiagnosticId Identity { get; } = identity;
        public int ExecutionCount { get; private set; }

        public IReadOnlyList<DiagnosticFeedback> Execute(
            Document document, View? view, Element targetElement)
            => Execute(document, view, targetElement, CancellationToken.None);

        public IReadOnlyList<DiagnosticFeedback> Execute(
            Document document, View? view, Element targetElement, CancellationToken cancellationToken)
        {
            ExecutionCount++;
            cancellation.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return [DiagnosticFeedback.Valid];
        }
    }
}
