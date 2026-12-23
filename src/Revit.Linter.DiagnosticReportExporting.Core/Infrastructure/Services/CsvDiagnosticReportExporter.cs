using System.Text;
using Revit.Linter.Core.Abstractions;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

internal sealed class CsvDiagnosticReportExporter : IDiagnosticReportExporter, IDiagnosticReportContentExporter
{
    public string Extension => ".csv";
    public string Filter => "CSV (*.csv)|*.csv";
    public string Format => "csv";
    public string ContentType => "text/csv";

    public void Export(
        string fileName,
        DiagnosticReportExportLabels labels,
        DiagnosticReportExportDocument document) =>
        File.WriteAllBytes(fileName, Render(labels, document));

    public byte[] Render(DiagnosticReportExportLabels labels, DiagnosticReportExportDocument document)
    {
        string listSeparator = labels.Culture.TextInfo.ListSeparator;
        char delimiter = listSeparator.Length > 0 ? listSeparator[0] : ',';
        StringBuilder content = new();
        AppendRow(content, delimiter,
            labels.SeverityHeader,
            labels.CodeHeader,
            labels.MessageHeader,
            labels.DocumentHeader,
            labels.CreatedHeader,
            labels.TagsHeader);

        foreach (DiagnosticReportExportItem item in document.Items)
            AppendRow(content, delimiter,
                item.SeverityDisplayName,
                item.Code,
                item.Message,
                item.Document,
                item.Created.ToString("G", labels.Culture),
                string.Join("; ", item.Tags));

        byte[] body = Encoding.UTF8.GetBytes(content.ToString());
        return [.. new UTF8Encoding(true).GetPreamble(), .. body];
    }

    private static void AppendRow(StringBuilder builder, char delimiter, params string?[] values)
    {
        for (int index = 0; index < values.Length; index++)
        {
            if (index > 0) builder.Append(delimiter);

            string value = values[index] ?? string.Empty;
            builder.Append(CsvFieldFormatter.Format(value, delimiter));
        }

        builder.AppendLine();
    }
}
