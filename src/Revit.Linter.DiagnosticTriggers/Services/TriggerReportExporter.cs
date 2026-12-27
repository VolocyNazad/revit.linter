using Revit.Linter.Localization;
using Autodesk.Revit.DB;
using Revit.Linter.Core.Abstractions.Models;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportProvider.Abstractions.Models;
using IDotUnderstand;
using Revit.Linter.ReportMessaging;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Builds and writes the report of one triggered run to its configured destinations.</summary>
internal sealed class TriggerReportExporter(
    TriggerReportDestinationWriter destinationWriter,
    IApplicationEnvironment environment)
{
    private static readonly Func<object?, IReadOnlyList<ReportLink>?> LinkProvider =
        static value => ReportLinks.TryGetLinks<ElementId>(value, static id => id.ToString());

    /// <summary>Exports the collected findings of one document.</summary>
    /// <param name="trigger">The trigger whose destinations receive the report.</param>
    /// <param name="document">The checked document.</param>
    /// <param name="collection">The findings of the run.</param>
    /// <param name="tagsByCode">The tags of the registered checks by code.</param>
    /// <param name="now">The local moment of the run.</param>
    public void Export(
        CompiledTrigger trigger,
        Document document,
        DiagnosticCollection collection,
        IReadOnlyDictionary<string, IReadOnlyList<string>> tagsByCode,
        DateTimeOffset now)
    {
        DiagnosticReportExportRequest request = CreateRequest(document, collection, tagsByCode, now);
        destinationWriter.Write(trigger.Name, trigger.Report, request, document.Title, now);
    }

    private DiagnosticReportExportRequest CreateRequest(
        Document document,
        DiagnosticCollection collection,
        IReadOnlyDictionary<string, IReadOnlyList<string>> tagsByCode,
        DateTimeOffset now)
    {
        List<DiagnosticReportExportItem> items = [];
        foreach (DiagnosticReport report in collection.Reports)
        {
            Dictionary<string, object> args = report.Message.Args.ToDictionary(pair => pair.Item1, pair => pair.Item2);
            string message = ReportMessageParser.Parse(report.Message.Format, args, LinkProvider).Text;
            items.Add(new DiagnosticReportExportItem(
                report.Severity.ToString(),
                DiagnosticSeverityLocalizations.GetString(report.Severity.ToString()),
                report.Code,
                message,
                document.Title,
                new DateTimeOffset(report.Created),
                report.IsObsolete,
                string.IsNullOrWhiteSpace(report.ObsoleteDescription) ? null : report.ObsoleteDescription,
                TryGetElementId(report.Target as Element)?.ToString(),
                report.TargetDependencies?
                    .OfType<Element>()
                    .Select(TryGetElementId)
                    .OfType<ElementId>()
                    .Select(elementId => elementId.ToString())
                    .ToArray() ?? [],
                tagsByCode.TryGetValue(report.Code, out IReadOnlyList<string>? tags) ? tags : DiagnosticTags.None));
        }

        DiagnosticReportExportLabels labels = DiagnosticReportExportLabelsFactory.Create(
            DiagnosticReportExportLocalizations.GetString,
            DiagnosticSeverityLocalizations.GetString);

        return DiagnosticReportExportRequest
            .Create(items, labels)
            .WithTotalItemCount(collection.Reports.Count)
            .ForDocument(document.Title)
            .WithEnvironment(
                environment.RevitVersion,
                environment.RevitBuild,
                environment.AddInVersion,
                now);
    }

    private static ElementId? TryGetElementId(Element? element)
    {
        if (element is null) return null;

        try
        {
            return element.IsValidObject ? element.Id : null;
        }
        catch (Autodesk.Revit.Exceptions.InvalidObjectException)
        {
            return null;
        }
    }
}
