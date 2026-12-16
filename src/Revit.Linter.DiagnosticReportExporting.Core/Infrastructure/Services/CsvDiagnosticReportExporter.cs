using System.IO;
using System.Text;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

internal sealed class CsvDiagnosticReportExporter : IDiagnosticReportExporter
{
    public string Extension => ".csv";
    public string Filter => "CSV (*.csv)|*.csv";

    public void Export(
        string fileName,
        DiagnosticReportExportLabels labels,
        DiagnosticReportExportDocument document)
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
            labels.TagsHeader,
            labels.IgnoredHeader);

        foreach (DiagnosticReportExportItem item in document.Items)
            AppendRow(content, delimiter,
                item.SeverityDisplayName,
                item.Code,
                item.Message,
                item.Document,
                item.Created.ToString("G", labels.Culture),
                string.Join("; ", item.Tags),
                item.IsIgnored ? labels.IgnoredText : string.Empty);

        File.WriteAllText(fileName, content.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static void AppendRow(StringBuilder builder, char delimiter, params string?[] values)
    {
        for (int index = 0; index < values.Length; index++)
        {
            if (index > 0) builder.Append(delimiter);

            string value = values[index] ?? string.Empty;
            bool requiresEscaping = value.Contains(delimiter)
                || value.Contains('"')
                || value.Contains('\r')
                || value.Contains('\n');
            if (!requiresEscaping)
            {
                builder.Append(value);
                continue;
            }

            builder.Append('"');
            builder.Append(value.Replace("\"", "\"\""));
            builder.Append('"');
        }

        builder.AppendLine();
    }
}
