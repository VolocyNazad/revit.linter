using Revit.Linter.Localization;

namespace Revit.Linter.FragileFamilyParametersDiagnostics;

internal static class FragileFamilyParametersDiagnosticLocalizations
{
    private const string ResourceBaseName =
        "Revit.Linter.Localization.FragileFamilyParametersDiagnostics.FragileFamilyParametersDiagnosticLocalizations";

    public static string GetString(string key) => LocalizationResourceReader.GetString(ResourceBaseName, key);
}
