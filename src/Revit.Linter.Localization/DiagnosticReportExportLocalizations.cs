namespace Revit.Linter.Localization;

/// <summary>Provides the localized labels shared by exported diagnostic reports.</summary>
public static class DiagnosticReportExportLocalizations
{
    private const string ResourceBaseName = "Revit.Linter.Localization.DiagnosticReportExportLocalizations";

    /// <summary>Gets a localized report export label.</summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The localized label, or <paramref name="key"/> when no resource exists.</returns>
    public static string GetString(string key) =>
        LocalizationResourceReader.GetString(ResourceBaseName, key);
}
