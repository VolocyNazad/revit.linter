using System.Globalization;

namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

// The wording of one invalid region lives in the resources, so the list reads naturally in every
// language. The placeholders are named, unlike string.Format positional ones, so they are filled by
// name.
internal static class RegionFormatting
{
    public static string Format(InvalidRegion region, Units units, ProbeDomain domain) => region switch
    {
        InvalidRegion.Point point => Fill(
            FragileFamilyParametersDiagnosticLocalizations.GetString("SHRD0043_regionAt"),
            ("value", FormatValue(point.Value, units, domain))),
        InvalidRegion.Range { Low: null, High: { } high } => Fill(
            FragileFamilyParametersDiagnosticLocalizations.GetString("SHRD0043_regionBelow"),
            ("value", FormatValue(high, units, domain))),
        InvalidRegion.Range { High: null, Low: { } low } => Fill(
            FragileFamilyParametersDiagnosticLocalizations.GetString("SHRD0043_regionAbove"),
            ("value", FormatValue(low, units, domain))),
        InvalidRegion.Range { Low: { } rangeLow, High: { } rangeHigh } => Fill(
            FragileFamilyParametersDiagnosticLocalizations.GetString("SHRD0043_regionBetween"),
            ("low", FormatValue(rangeLow, units, domain)),
            ("high", FormatValue(rangeHigh, units, domain))),
        _ => throw new InvalidOperationException("The invalid region kind is unknown."),
    };

    // Revit formats the value in the unit of the parameter and localizes the symbol according to the
    // Revit language, which is what the user sees in the family editor. The number itself is
    // formatted with the process culture, which may differ from the interface language, so the
    // decimal separator is aligned with the interface culture.
    private static string FormatValue(double value, Units units, ProbeDomain domain)
    {
        ForgeTypeId? spec = domain.Spec;
        ForgeTypeId? unit = domain.Unit;
        // A number or an integer parameter carries no unit, so its value is printed as a plain
        // number.
        if (spec is null || unit is null) return FormatNumber(value);

        try
        {
            double accuracy = domain.ReportAccuracy;
            using FormatOptions options = new(unit);
            if (options.IsValidAccuracy(accuracy)) options.Accuracy = accuracy;
            options.SuppressTrailingZeros = true;
            options.UseDigitGrouping = false;
            using FormatValueOptions valueOptions = new();
            valueOptions.SetFormatOptions(options);
            valueOptions.AppendUnitSymbol = true;
            return LocalizeNumber(UnitFormatUtils.Format(units, spec, value, forEditing: false, valueOptions));
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            // A value that Revit cannot format is still reported as a number in the unit of the
            // parameter, without a symbol.
            return FormatNumber(UnitUtils.ConvertFromInternalUnits(value, unit));
        }
    }

    // The Revit failure text usually ends with a period, and the message template adds its own.
    public static string TrimError(string message)
    {
        string trimmed = message.Trim();
        while (trimmed.EndsWith(".", StringComparison.Ordinal))
            trimmed = trimmed.Substring(0, trimmed.Length - 1).TrimEnd();
        return trimmed;
    }

    private static string FormatNumber(double value) =>
        LocalizeNumber(value.ToString("0.###", CultureInfo.InvariantCulture));

    private static string LocalizeNumber(string text)
    {
        string separator = CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator;
        return string.Equals(separator, ".", StringComparison.Ordinal) ? text : text.Replace(".", separator);
    }

    private static string Fill(string pattern, params (string Name, string Value)[] values)
    {
        // The comparison overload is not available on .NET Framework, and the placeholders are
        // plain ASCII tokens, so the simple overload is enough.
        foreach ((string name, string value) in values)
            pattern = pattern.Replace("{" + name + "}", value);

        return pattern;
    }
}
