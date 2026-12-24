using Revit.Linter.ConfigurationPath.Abstractions;
using Revit.Linter.Core.Abstractions;
using Revit.Linter.DiagnosticReportExporting.Abstractions.Models;
using System.Globalization;

namespace Revit.Linter.DiagnosticTriggers.Services;

/// <summary>Expands the local report path template of a trigger destination.</summary>
internal static class TriggerReportPath
{
    /// <summary>Expands the placeholders of a destination path template.</summary>
    /// <param name="template">The configured path template.</param>
    /// <param name="documentsDirectory">The user's Documents folder.</param>
    /// <param name="documentTitle">The title of the checked document.</param>
    /// <param name="timestamp">The local moment of the triggered run.</param>
    /// <param name="format">The configured format, or <see langword="null"/> to take it from the template extension.</param>
    public static string Expand(
        string template,
        string documentsDirectory,
        string documentTitle,
        DateTimeOffset timestamp,
        string? format)
    {
        DateTime local = timestamp.LocalDateTime;
        string safeTitle = SanitizeFileName(documentTitle);
        string expanded = Environment.ExpandEnvironmentVariables(template)
            .Replace("%DOCUMENTS%", documentsDirectory)
            .Replace("{doc}", safeTitle)
            .Replace("{document}", safeTitle)
            .Replace("{date}", local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            .Replace("%Y", local.ToString("yyyy", CultureInfo.InvariantCulture))
            .Replace("%m", local.ToString("MM", CultureInfo.InvariantCulture))
            .Replace("%d", local.ToString("dd", CultureInfo.InvariantCulture))
            .Replace("%H", local.ToString("HH", CultureInfo.InvariantCulture))
            .Replace("%M", local.ToString("mm", CultureInfo.InvariantCulture))
            .Replace("%S", local.ToString("ss", CultureInfo.InvariantCulture))
            .Replace('/', Path.DirectorySeparatorChar);

        string? normalizedFormat = NormalizeFormat(format);
        if (string.IsNullOrWhiteSpace(expanded)) expanded = safeTitle;
        if (normalizedFormat is not null)
            expanded = Path.ChangeExtension(expanded, normalizedFormat);
        else if (string.IsNullOrWhiteSpace(Path.GetExtension(expanded)))
            expanded = Path.ChangeExtension(expanded, ".html");

        return expanded;
    }

    /// <summary>Returns the expanded path, adding a numeric suffix when the file already exists.</summary>
    /// <param name="path">The expanded path.</param>
    /// <param name="fileExists">Tests whether a path already exists.</param>
    public static string MakeUnique(string path, Func<string, bool> fileExists) =>
        UniqueFilePath.Create(path, fileExists);

    private static string? NormalizeFormat(string? format)
    {
        string normalized = DiagnosticReportFormat.Normalize(format);
        return normalized.Length == 0 ? null : "." + normalized;
    }

    private static string SanitizeFileName(string documentTitle)
    {
        string value = string.IsNullOrWhiteSpace(documentTitle) ? "document" : documentTitle.Trim();
        return FileNameSanitizer.Sanitize(value);
    }
}
