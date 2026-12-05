namespace Revit.Linter.ElementDiagnostics;

/// <summary>Checks whether model lengths sit on a whole or half unit in the document units.</summary>
internal static class TolerantLengthCheck
{
    private const double Tolerance = 0.5;
    private const int RoundingDigits = 7;
    private const double Epsilon = 1e-9;

    /// <summary>Returns a valid result when every length is a whole or half document unit.</summary>
    /// <param name="document">The document that supplies the length format.</param>
    /// <param name="lengths">The lengths in Revit internal units.</param>
    public static DiagnosticFeedback Check(Document document, IEnumerable<double> lengths)
    {
        FormatOptions formatOptions = document.GetUnits().GetFormatOptions(SpecTypeId.Length);
        ForgeTypeId unitTypeId = formatOptions.GetUnitTypeId();
        bool tolerant = lengths
            .Select(length => UnitUtils.ConvertFromInternalUnits(length, unitTypeId))
            .Select(Math.Abs)
            .Select(length => Math.Round(length, RoundingDigits))
            .All(length => length % Tolerance <= Epsilon);
        return new DiagnosticFeedback(
            tolerant ? DiagnosticVerdict.Valid : DiagnosticVerdict.NotValid);
    }
}
