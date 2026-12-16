using System.Globalization;

namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

internal static class ProbeSignature
{
    // The checked values are the current values of every candidate parameter. Two types with the
    // same values are probed once: the check assumes the behaviour of a type follows its parameters.
    public static string Build(FamilyType type, IReadOnlyList<FamilyParameter> parameters)
    {
        List<string> parts = new(parameters.Count);
        foreach (FamilyParameter parameter in parameters)
        {
            double? value = ReadValue(type, parameter);
            parts.Add(parameter.Id.ToString() + "=" + (value?.ToString("R", CultureInfo.InvariantCulture) ?? "null"));
        }

        return string.Join("|", parts);
    }

    // A numeric parameter holds either a double or a whole number, and Revit reads each through its
    // own accessor: a double read of an integer parameter returns null.
    public static double? ReadValue(FamilyType type, FamilyParameter parameter)
    {
        try
        {
            double? value = type.AsDouble(parameter);
            if (value is not null) return value;
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            // Not a double parameter: the whole number is read below.
        }

        try
        {
            return type.AsInteger(parameter);
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            // A value that cannot be read is not probed; the other types and the samples still run.
            return null;
        }
    }
}
