using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Services;

namespace Revit.Linter.DiagnosticReportExporting.Infrastructure.Services;

internal sealed class HtmlDiagnosticReportExporter : IDiagnosticReportExporter
{
    // The severity names are the stable DiagnosticSeverity enum names. They are compared as text so this
    // module stays free of a Revit API dependency; the presenter supplies them through the export items.
    private const string ErrorSeverity = "Error";
    private const string WarningSeverity = "Warning";
    private const string MessageSeverity = "Message";

    public string Extension => ".html";
    public string Filter => "HTML (*.html)|*.html";

    public void Export(
        string fileName,
        DiagnosticReportExportLabels labels,
        DiagnosticReportExportDocument document)
    {
        IReadOnlyCollection<DiagnosticReportExportItem> items = document.Items;
        int errorCount = items.Count(item => item.Severity == ErrorSeverity);
        int warningCount = items.Count(item => item.Severity == WarningSeverity);
        int messageCount = items.Count(item => item.Severity == MessageSeverity);

        StringBuilder content = new();
        content.AppendLine("<!DOCTYPE html>")
            .Append("<html lang=\"").Append(Encode(labels.UiCulture.TwoLetterISOLanguageName)).AppendLine("\">")
            .AppendLine("<head>")
            .AppendLine("<meta charset=\"utf-8\">")
            .AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            .Append("<title>").Append(Encode(labels.ReportTitle)).AppendLine("</title>")
            .AppendLine("<style>")
            .AppendLine("body{margin:0;background:#f5f7fa;color:#172033;font-family:Segoe UI,Arial,sans-serif;font-size:14px}")
            .AppendLine("main{max-width:1200px;margin:0 auto;padding:32px 24px 48px}")
            .AppendLine("h1{margin:0 0 8px;font-size:28px}h2{margin:32px 0 12px;font-size:18px}")
            .AppendLine(".meta{color:#5d6678;margin-bottom:24px}.meta span+span:before{content:' · ';padding:0 6px}")
            .AppendLine(".cards{display:grid;grid-template-columns:repeat(4,minmax(130px,1fr));gap:12px}")
            .AppendLine(".card{background:#fff;border:1px solid #dfe3eb;border-radius:8px;padding:16px}.card strong{display:block;font-size:26px;margin-bottom:4px}")
            .AppendLine(".error{border-top:4px solid #c62828}.warning{border-top:4px solid #ef8c00}.message{border-top:4px solid #1976d2}.total{border-top:4px solid #48566a}")
            .AppendLine(".table-wrap{overflow-x:auto;background:#fff;border:1px solid #dfe3eb;border-radius:8px}")
            .AppendLine("table{width:100%;border-collapse:collapse}th,td{box-sizing:border-box;padding:10px 12px;text-align:left;vertical-align:top;border-bottom:1px solid #e6e9ef}th{background:#eef1f6;white-space:nowrap}tr:last-child td{border-bottom:0}.count{width:1%;text-align:right}.message-cell{white-space:pre-wrap;min-width:320px}")
            .AppendLine(".empty{padding:24px;text-align:center;color:#5d6678}")
            .AppendLine(".report-toolbar{display:grid;grid-template-columns:repeat(auto-fit,minmax(145px,1fr));gap:10px;align-items:end;background:#fff;border:1px solid #dfe3eb;border-radius:8px;padding:12px;margin-bottom:12px}")
            .AppendLine(".report-toolbar label{display:block;margin-bottom:4px;color:#5d6678;font-size:12px}")
            .AppendLine(".report-toolbar input,.report-toolbar select{width:100%;box-sizing:border-box;padding:7px 9px;border:1px solid #c9d0dc;border-radius:5px;background:#fff;color:inherit;font:inherit}")
            .AppendLine(".report-toolbar .search-field{grid-column:1/-1}")
            .AppendLine(".report-toolbar .search-field input{padding:10px 12px;font-size:15px}")
            .AppendLine(".report-toolbar button{padding:7px 10px;border:1px solid #c9d0dc;border-radius:5px;background:#eef1f6;color:inherit;font:inherit;cursor:pointer}")
            .AppendLine(".report-toolbar button:hover{background:#e2e7ef}")
            .AppendLine(".report-count{grid-column:1/-1;color:#5d6678;font-size:12px}")
            .AppendLine(".sort{border:0;background:transparent;color:inherit;font:inherit;font-weight:600;cursor:pointer;padding:0;text-align:left}.sort-arrow{color:#5d6678}")
            .AppendLine("tr.group td{padding:8px 12px;background:#eef1f6;font-weight:600;border-bottom:1px solid #dfe3eb}")
            .AppendLine(".group-toggle{border:0;background:transparent;color:inherit;font:inherit;font-weight:600;cursor:pointer;padding:0;text-align:left}")
            .AppendLine(".group-toggle:before{content:'▾ '}.group-toggle.collapsed:before{content:'▸ '}")
            .AppendLine("#details-table th{position:relative;overflow:hidden}#details-table td{overflow-wrap:anywhere}")
            .AppendLine(".col-resizer{position:absolute;top:0;right:0;width:8px;height:100%;cursor:col-resize;touch-action:none}")
            .AppendLine(".col-resizer:before{content:'';position:absolute;top:50%;right:2px;width:3px;height:18px;margin-top:-9px;border-radius:2px;background:#b6bfcd}")
            .AppendLine(".col-resizer:hover{background:#c9d0dc}.col-resizer:hover:before{top:0;right:3px;width:2px;height:100%;margin-top:0;border-radius:0;background:#5d6678}")
            .AppendLine("body.resizing{cursor:col-resize;user-select:none}")
            .AppendLine("tr.hidden{display:none}")
            .AppendLine("tr[data-ignored=\"true\"] td{color:#5d6678}")
            .AppendLine(".ignored-badge{display:inline-block;margin-left:6px;padding:1px 5px;border:1px solid #9aa4b2;border-radius:3px;font-size:11px;color:#5d6678;background:#eef1f6;white-space:nowrap}")
            .AppendLine("@media(max-width:700px){main{padding:20px 12px}.cards{grid-template-columns:repeat(2,1fr)}}")
            .AppendLine("@media print{body{background:#fff}main{max-width:none;padding:0}.card,.table-wrap{break-inside:avoid}.table-wrap{overflow:visible}.report-toolbar{display:none}}")
            .AppendLine("</style>")
            .AppendLine("</head>")
            .AppendLine("<body><main>")
            .Append("<h1>").Append(Encode(labels.ReportTitle)).AppendLine("</h1>")
            .Append("<div class=\"meta\"><span>").Append(Encode(labels.DocumentHeader)).Append(": ")
            .Append(Encode(document.Metadata.DocumentTitle)).Append("</span><span>").Append(Encode(labels.GeneratedLabel)).Append(": ")
            .Append(Encode(document.Metadata.ExportedAt.ToString("G", labels.Culture))).AppendLine("</span></div>")
            .AppendLine("<section class=\"cards\">");

        AppendSummaryCard(content, labels, "total", labels.TotalLabel, items.Count);
        AppendSummaryCard(content, labels, "error", labels.ErrorText, errorCount);
        AppendSummaryCard(content, labels, "warning", labels.WarningText, warningCount);
        AppendSummaryCard(content, labels, "message", labels.MessageText, messageCount);

        content.AppendLine("</section>")
            .Append("<h2>").Append(Encode(labels.SummaryByCodeTitle)).AppendLine("</h2>")
            .AppendLine("<div class=\"table-wrap\"><table><thead><tr>")
            .Append("<th>").Append(Encode(labels.CodeHeader)).Append("</th><th class=\"count\">")
            .Append(Encode(labels.CountHeader)).AppendLine("</th></tr></thead><tbody>");

        foreach (IGrouping<string, DiagnosticReportExportItem> group in items
                     .GroupBy(item => item.Code)
                     .OrderByDescending(group => group.Count())
                     .ThenBy(group => group.Key, StringComparer.CurrentCulture))
        {
            content.Append("<tr><td>").Append(Encode(group.Key)).Append("</td><td class=\"count\">")
                .Append(group.Count().ToString(labels.Culture)).AppendLine("</td></tr>");
        }

        content.AppendLine("</tbody></table></div>")
            .Append("<h2>").Append(Encode(labels.DetailsTitle)).AppendLine("</h2>");

        if (items.Count == 0)
        {
            content.Append("<div class=\"table-wrap empty\">").Append(Encode(labels.NoResultsText)).AppendLine("</div>");
        }
        else
        {
            AppendDetailsTable(content, labels, items);
        }

        content.AppendLine("</main></body></html>");
        File.WriteAllText(fileName, content.ToString(), new UTF8Encoding(false));
    }

    private static void AppendSummaryCard(
        StringBuilder content,
        DiagnosticReportExportLabels labels,
        string style,
        string title,
        int count)
    {
        content.Append("<div class=\"card ").Append(style).Append("\"><strong>")
            .Append(count.ToString(labels.Culture)).Append("</strong><span>")
            .Append(Encode(title)).AppendLine("</span></div>");
    }

    private static void AppendDetailsTable(
        StringBuilder content,
        DiagnosticReportExportLabels labels,
        IEnumerable<DiagnosticReportExportItem> items)
    {
        AppendToolbar(content, labels);
        content.AppendLine("<div class=\"table-wrap\"><table id=\"details-table\"><thead><tr>")
            .Append("<th><button type=\"button\" class=\"sort\" data-sort=\"severity\">")
            .Append(Encode(labels.SeverityHeader)).Append("<span class=\"sort-arrow\" aria-hidden=\"true\"></span></button></th>")
            .Append("<th><button type=\"button\" class=\"sort\" data-sort=\"code\">")
            .Append(Encode(labels.CodeHeader)).Append("<span class=\"sort-arrow\" aria-hidden=\"true\"></span></button></th>")
            .Append("<th><button type=\"button\" class=\"sort\" data-sort=\"message\">")
            .Append(Encode(labels.MessageHeader)).Append("<span class=\"sort-arrow\" aria-hidden=\"true\"></span></button></th>")
            .Append("<th><button type=\"button\" class=\"sort\" data-sort=\"document\">")
            .Append(Encode(labels.DocumentHeader)).Append("<span class=\"sort-arrow\" aria-hidden=\"true\"></span></button></th>")
            .Append("<th><button type=\"button\" class=\"sort\" data-sort=\"created\">")
            .Append(Encode(labels.CreatedHeader)).Append("<span class=\"sort-arrow\" aria-hidden=\"true\"></span></button></th>")
            .Append("<th><button type=\"button\" class=\"sort\" data-sort=\"tags\">")
            .Append(Encode(labels.TagsHeader)).Append("<span class=\"sort-arrow\" aria-hidden=\"true\"></span></button></th>")
            .AppendLine("</tr></thead><tbody id=\"details-body\">");

        foreach (DiagnosticReportExportItem item in items)
        {
            content.Append("<tr data-severity=\"").Append(Encode(item.Severity))
                .Append("\" data-code=\"").Append(Encode(item.Code))
                .Append("\" data-document=\"").Append(Encode(item.Document))
                .Append("\" data-created=\"").Append(Encode(item.Created.ToString("O", CultureInfo.InvariantCulture)))
                .Append("\" data-tags=\"").Append(Encode(string.Join("|", item.Tags)))
                .Append("\" data-ignored=\"").Append(item.IsIgnored ? "true" : "false")
                .Append("\"><td>").Append(Encode(item.SeverityDisplayName));
            if (item.IsIgnored)
                content.Append("<span class=\"ignored-badge\">").Append(Encode(labels.IgnoredText)).Append("</span>");
            content.Append("</td><td>")
                .Append(Encode(item.Code)).Append("</td><td class=\"message-cell\">")
                .Append(Encode(item.Message)).Append("</td><td>").Append(Encode(item.Document))
                .Append("</td><td>").Append(Encode(item.Created.ToString("G", labels.Culture)))
                .Append("</td><td>").Append(Encode(string.Join("; ", item.Tags)))
                .AppendLine("</td></tr>");
        }

        content.AppendLine("</tbody></table></div>")
            .AppendLine(DetailsScript);
    }

    private static void AppendToolbar(StringBuilder content, DiagnosticReportExportLabels labels)
    {
        content.AppendLine("<div class=\"report-toolbar\">")
            .Append("<div class=\"search-field\"><label for=\"report-search\">").Append(Encode(labels.SearchLabel))
            .Append("</label><input id=\"report-search\" type=\"search\" placeholder=\"")
            .Append(Encode(labels.SearchPlaceholder)).AppendLine("\"></div>")
            .Append("<div><label for=\"report-severity\">").Append(Encode(labels.SeverityFilterLabel))
            .Append("</label><select id=\"report-severity\"><option value=\"\">").Append(Encode(labels.AllText))
            .Append("</option><option value=\"").Append(ErrorSeverity).Append("\">").Append(Encode(labels.ErrorText))
            .Append("</option><option value=\"").Append(WarningSeverity).Append("\">").Append(Encode(labels.WarningText))
            .Append("</option><option value=\"").Append(MessageSeverity).Append("\">").Append(Encode(labels.MessageText))
            .AppendLine("</option></select></div>")
            .Append("<div><label for=\"report-code\">").Append(Encode(labels.CodeFilterLabel))
            .Append("</label><select id=\"report-code\"><option value=\"\">").Append(Encode(labels.AllText))
            .AppendLine("</option></select></div>")
            .Append("<div><label for=\"report-document\">").Append(Encode(labels.DocumentFilterLabel))
            .Append("</label><select id=\"report-document\"><option value=\"\">").Append(Encode(labels.AllText))
            .AppendLine("</option></select></div>")
            .Append("<div><label for=\"report-tag\">").Append(Encode(labels.TagFilterLabel))
            .Append("</label><select id=\"report-tag\"><option value=\"\">").Append(Encode(labels.AllText))
            .AppendLine("</option></select></div>")
            .Append("<div><label for=\"report-group\">").Append(Encode(labels.GroupByLabel))
            .Append("</label><select id=\"report-group\"><option value=\"\">").Append(Encode(labels.GroupNoneText))
            .Append("</option><option value=\"severity\">").Append(Encode(labels.SeverityHeader))
            .Append("</option><option value=\"code\">").Append(Encode(labels.CodeHeader))
            .Append("</option><option value=\"document\">").Append(Encode(labels.DocumentHeader))
            .AppendLine("</option></select></div>")
            .Append("<div><button type=\"button\" id=\"report-reset-columns\">").Append(Encode(labels.ResetColumnWidthsText))
            .AppendLine("</button></div>")
            .Append("<div><button type=\"button\" id=\"report-clear\">").Append(Encode(labels.ClearFiltersText))
            .AppendLine("</button></div>")
            .Append("<div class=\"report-count\" id=\"report-count\" data-format=\"")
            .Append(Encode(labels.FilteredCountFormat)).AppendLine("\"></div>")
            .AppendLine("</div>");
    }

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private const string DetailsScript = """
<script>
(() => {
  const body = document.getElementById('details-body');
  if (!body) return;
  const table = document.getElementById('details-table');
  const search = document.getElementById('report-search');
  const severity = document.getElementById('report-severity');
  const code = document.getElementById('report-code');
  const documentFilter = document.getElementById('report-document');
  const tag = document.getElementById('report-tag');
  const group = document.getElementById('report-group');
  const resetColumns = document.getElementById('report-reset-columns');
  const clear = document.getElementById('report-clear');
  const count = document.getElementById('report-count');
  if (!table || !search || !severity || !code || !documentFilter || !tag || !group || !resetColumns || !clear || !count) return;

  const lang = document.documentElement.lang || 'en';
  const collator = new Intl.Collator(lang, { sensitivity: 'base', numeric: true });
  const severityRank = { Error: 0, Warning: 1, Message: 2 };
  const severityLabels = {};
  Array.from(severity.options).forEach(option => {
    if (option.value) severityLabels[option.value] = option.textContent;
  });

  const rows = Array.from(body.querySelectorAll('tr')).map((tr, index) => ({
    tr,
    index,
    severity: tr.dataset.severity || '',
    code: tr.dataset.code || '',
    document: tr.dataset.document || '',
    created: tr.dataset.created || '',
    tags: (tr.dataset.tags || '').split('|').filter(Boolean),
    message: tr.cells[2] ? tr.cells[2].textContent : '',
    tagsText: tr.cells[5] ? tr.cells[5].textContent : ''
  }));
  rows.forEach(row => {
    row.search = (row.code + ' ' + row.message + ' ' + row.document + ' ' + row.tags.join(' '))
      .toLocaleLowerCase(lang);
  });

  const collapsed = new Set();
  let sortKey = '';
  let sortDirection = 1;

  function fillSelect(select, values) {
    Array.from(new Set(values.filter(Boolean))).sort(collator.compare).forEach(value => {
      const option = document.createElement('option');
      option.value = value;
      option.textContent = value;
      select.append(option);
    });
  }
  fillSelect(code, rows.map(row => row.code));
  fillSelect(documentFilter, rows.map(row => row.document));
  fillSelect(tag, rows.flatMap(row => row.tags));

  function matches(row) {
    const query = search.value.trim().toLocaleLowerCase(lang);
    if (query && !row.search.includes(query)) return false;
    if (severity.value && row.severity !== severity.value) return false;
    if (code.value && row.code !== code.value) return false;
    if (documentFilter.value && row.document !== documentFilter.value) return false;
    if (tag.value && !row.tags.includes(tag.value)) return false;
    return true;
  }

  function compare(a, b) {
    let result = 0;
    switch (sortKey) {
      case 'severity':
        result = (severityRank[a.severity] ?? 99) - (severityRank[b.severity] ?? 99);
        break;
      case 'created':
        result = Date.parse(a.created) - Date.parse(b.created);
        if (Number.isNaN(result)) result = a.created.localeCompare(b.created);
        break;
      case 'message':
        result = collator.compare(a.message, b.message);
        break;
      case 'tags':
        result = collator.compare(a.tagsText, b.tagsText);
        break;
      default:
        result = collator.compare(a[sortKey] || '', b[sortKey] || '');
        break;
    }
    return result === 0 ? a.index - b.index : result;
  }

  function groupKey(row) {
    switch (group.value) {
      case 'severity': return row.severity;
      case 'code': return row.code;
      case 'document': return row.document;
      default: return '';
    }
  }

  function groupLabel(key) {
    return group.value === 'severity' ? (severityLabels[key] || key) : key;
  }

  function render() {
    const filtered = rows.filter(matches);
    const sorted = filtered.slice().sort((a, b) =>
      sortKey ? compare(a, b) * sortDirection : a.index - b.index);
    body.textContent = '';
    rows.forEach(row => row.tr.classList.remove('hidden'));

    if (!group.value) {
      sorted.forEach(row => body.append(row.tr));
    } else {
      const groups = new Map();
      sorted.forEach(row => {
        const key = groupKey(row);
        if (!groups.has(key)) groups.set(key, []);
        groups.get(key).push(row);
      });
      const keys = Array.from(groups.keys()).sort((a, b) =>
        group.value === 'severity'
          ? (severityRank[a] ?? 99) - (severityRank[b] ?? 99)
          : collator.compare(groupLabel(a), groupLabel(b)));
      keys.forEach(key => {
        const groupRow = document.createElement('tr');
        groupRow.className = 'group';
        const cell = document.createElement('td');
        cell.colSpan = 6;
        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'group-toggle';
        if (collapsed.has(key)) button.classList.add('collapsed');
        button.textContent = groupLabel(key) + ' (' + groups.get(key).length + ')';
        button.addEventListener('click', () => {
          if (collapsed.has(key)) collapsed.delete(key);
          else collapsed.add(key);
          render();
        });
        cell.append(button);
        groupRow.append(cell);
        body.append(groupRow);
        groups.get(key).forEach(row => {
          if (collapsed.has(key)) row.tr.classList.add('hidden');
          body.append(row.tr);
        });
      });
    }

    count.textContent = count.dataset.format
      .replace('{0}', filtered.length)
      .replace('{1}', rows.length);
    updateSortIndicators();
  }

  function updateSortIndicators() {
    document.querySelectorAll('.sort').forEach(button => {
      const header = button.closest('th');
      const arrow = button.querySelector('.sort-arrow');
      const active = button.dataset.sort === sortKey;
      header.setAttribute('aria-sort', active ? (sortDirection > 0 ? 'ascending' : 'descending') : 'none');
      arrow.textContent = active ? (sortDirection > 0 ? ' ▲' : ' ▼') : '';
    });
  }

  document.querySelectorAll('.sort').forEach(button => {
    button.addEventListener('click', () => {
      const key = button.dataset.sort;
      if (sortKey === key) sortDirection = -sortDirection;
      else {
        sortKey = key;
        sortDirection = 1;
      }
      render();
    });
  });

  [search, severity, code, documentFilter, tag].forEach(element => {
    element.addEventListener(element.tagName === 'INPUT' ? 'input' : 'change', render);
  });
  group.addEventListener('change', () => {
    collapsed.clear();
    render();
  });
  clear.addEventListener('click', () => {
    search.value = '';
    severity.value = '';
    code.value = '';
    documentFilter.value = '';
    tag.value = '';
    group.value = '';
    sortKey = '';
    sortDirection = 1;
    collapsed.clear();
    render();
  });

  const headerCells = Array.from(table.querySelectorAll('thead th'));
  const minimumColumnWidth = 80;
  let columnWidths = null;

  function applyColumnWidths() {
    headerCells.forEach((cell, index) => {
      cell.style.width = columnWidths[index] + 'px';
    });
  }

  function startColumnResize(event, index) {
    if (event.button !== 0) return;
    event.preventDefault();
    if (!columnWidths) {
      columnWidths = headerCells.map(cell => cell.getBoundingClientRect().width);
      table.style.tableLayout = 'fixed';
      applyColumnWidths();
    }
    const startX = event.clientX;
    const startWidth = columnWidths[index];
    const pairWidth = startWidth + columnWidths[index + 1];
    const limit = Math.min(minimumColumnWidth, pairWidth / 2);

    function move(moveEvent) {
      const width = Math.min(
        Math.max(startWidth + moveEvent.clientX - startX, limit),
        pairWidth - limit);
      columnWidths[index] = width;
      columnWidths[index + 1] = pairWidth - width;
      applyColumnWidths();
    }
    function stop() {
      document.removeEventListener('pointermove', move);
      document.removeEventListener('pointerup', stop);
      document.removeEventListener('pointercancel', stop);
      document.body.classList.remove('resizing');
    }
    document.body.classList.add('resizing');
    document.addEventListener('pointermove', move);
    document.addEventListener('pointerup', stop);
    document.addEventListener('pointercancel', stop);
  }

  headerCells.slice(0, -1).forEach((cell, index) => {
    const resizer = document.createElement('span');
    resizer.className = 'col-resizer';
    resizer.setAttribute('aria-hidden', 'true');
    resizer.addEventListener('pointerdown', event => startColumnResize(event, index));
    cell.append(resizer);
  });

  resetColumns.addEventListener('click', () => {
    columnWidths = null;
    table.style.tableLayout = '';
    headerCells.forEach(cell => {
      cell.style.width = '';
    });
  });

  render();
})();
</script>
""";
}
