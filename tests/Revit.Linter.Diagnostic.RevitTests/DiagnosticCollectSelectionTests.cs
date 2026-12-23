using Microsoft.Extensions.DependencyInjection;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.Diagnostic.Abstractions.Services;

namespace Revit.Linter.Diagnostic.RevitTests;

public sealed class DiagnosticCollectSelectionTests : DiagnosticTestBase
{
    [Test]
    public async Task Collect_runs_only_the_included_document_diagnostic_codes()
    {
        DocumentDiagnosticId firstId = CreateDocumentId("DOC-FIRST");
        DocumentDiagnosticId secondId = CreateDocumentId("DOC-SECOND");
        DocumentDiagnostic first = new(firstId, new DiagnosticFeedback(DiagnosticVerdict.NotValid));
        DocumentDiagnostic second = new(secondId, new DiagnosticFeedback(DiagnosticVerdict.NotValid));
        using ServiceProvider services = CreateServices(documentDiagnostics:
        [
            CreateDocumentRegistration(firstId, first),
            CreateDocumentRegistration(secondId, second),
        ]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();

        DiagnosticCollection selected = service.Collect(_document!, null, ["DOC-SECOND"]);
        DiagnosticCollection all = service.Collect(_document!, null, null);
        DiagnosticCollection none = service.Collect(_document!, null, []);

        await Assert.That(selected.Reports.Select(report => report.Code).SequenceEqual(["DOC-SECOND"])).IsTrue();
        await Assert.That(all.Reports.Select(report => report.Code).OrderBy(code => code).SequenceEqual(["DOC-FIRST", "DOC-SECOND"])).IsTrue();
        await Assert.That(none.Reports).IsEmpty();
        await Assert.That(first.ExecutionCount).IsEqualTo(1);
        await Assert.That(second.ExecutionCount).IsEqualTo(2);
    }

    [Test]
    public async Task Collect_can_skip_on_demand_checks_for_a_closing_run()
    {
        DocumentDiagnosticId regularId = CreateDocumentId("DOC-REGULAR");
        DocumentDiagnosticId onDemandId = CreateDocumentId("DOC-ON-DEMAND", runsOnDemand: true);
        DocumentDiagnostic regular = new(regularId, new DiagnosticFeedback(DiagnosticVerdict.NotValid));
        DocumentDiagnostic onDemand = new(onDemandId, new DiagnosticFeedback(DiagnosticVerdict.NotValid));
        using ServiceProvider services = CreateServices(documentDiagnostics:
        [
            CreateDocumentRegistration(regularId, regular),
            CreateDocumentRegistration(onDemandId, onDemand),
        ]);
        IDiagnosticService service = services.GetRequiredService<IDiagnosticService>();

        service.Collect(_document!, null, null, skipOnDemand: true);

        await Assert.That(regular.ExecutionCount).IsEqualTo(1);
        await Assert.That(onDemand.ExecutionCount).IsEqualTo(0);
    }
}
