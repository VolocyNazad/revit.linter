namespace Revit.Linter.DiagnosticReportExporting.Abstractions.Models;

/// <summary>Normalizes diagnostic report format names.</summary>
public static class DiagnosticReportFormat
{
    /// <summary>Returns the lower-case format name without a leading dot.</summary>
    /// <param name="format">The configured format, or <see langword="null"/>.</param>
    /// <returns>The normalized format, or an empty string when no format is configured.</returns>
    public static string Normalize(string? format) =>
        format is null ? string.Empty : format.Trim().TrimStart('.').ToLowerInvariant();
}
