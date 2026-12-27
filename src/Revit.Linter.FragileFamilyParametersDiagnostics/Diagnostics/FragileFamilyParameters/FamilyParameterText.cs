namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

// A family parameter name is read through the definition, and Revit can refuse to name a parameter
// of a strange family. The name is then empty: the log and the report show nothing instead of
// failing the run.
internal static class FamilyParameterText
{
    public static string ReadName(FamilyParameter parameter)
    {
        try
        {
            return parameter.Definition.Name;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }
}
