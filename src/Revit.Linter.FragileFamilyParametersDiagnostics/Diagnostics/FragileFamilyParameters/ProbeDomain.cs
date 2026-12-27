using System.Globalization;

namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

// The tested domain of one numeric family parameter. A length is tested from zero to ten metres,
// an angle in degrees on both sides of zero, any other quantity from zero to one hundred in its own
// unit, and an integer parameter in whole numbers from zero to one hundred. The steps decide how
// fine a boundary is reported and how many times Revit rebuilds the geometry.
internal sealed record ProbeDomain(
    double Cap,
    double Floor,
    double Step,
    double Precision,
    ForgeTypeId? Spec,
    ForgeTypeId? Unit,
    bool IsWholeNumbers,
    bool SuppressZeroPoint)
{
    private const double LengthCapMeters = 10;
    private const double AngleCapDegrees = 360;
    private const double QuantityCap = 100;

    // The smallest step of the search, which is also the floor of the gallop offset.
    private const double LengthStepMillimeters = 1;
    private const double AngleStepDegrees = 1;
    private const double QuantityStep = 1;

    // The precision is also the accuracy of the reported boundary, so the check tests and prints the
    // same number of digits. An invalid run narrower than twice the precision is one value.
    private const double LengthPrecisionMillimeters = 1;
    private const double AnglePrecisionDegrees = 0.1;
    private const double QuantityPrecision = 0.1;

    // A whole number moves in steps of one, and the bisection stops one step apart.
    private const double WholeNumberStep = 1;
    private const double WholeNumberPrecision = 1;

    public static bool TryCreate(FamilyParameter parameter, out ProbeDomain? domain)
    {
        domain = null;
        if (parameter.StorageType == StorageType.Integer)
        {
            // The integer candidate is the count of an array, which Revit sets as a whole number.
            domain = CreateWholeNumbers();
            return true;
        }

        if (parameter.StorageType != StorageType.Double) return false;

        ForgeTypeId? spec;
        try
        {
            spec = ReadSpec(parameter);
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            return false;
        }

        if (spec is null) return false;
        if (SpecTypeId.Length.Equals(spec)) return TryCreateLength(parameter, spec, out domain);
        if (SpecTypeId.Angle.Equals(spec)) return TryCreateAngle(parameter, spec, out domain);

        // A number carries no unit, and a quantity Revit gives no unit for is still searched: the
        // report then prints plain numbers.
        if (SpecTypeId.Number.Equals(spec)
            || !TryReadUnit(parameter, out ForgeTypeId? unit)
            || unit is null)
        {
            domain = CreatePlainQuantity();
            return true;
        }

        domain = CreateMeasuredQuantity(spec, unit);
        return true;
    }

    // The precision converted to the parameter's unit: the number the report prints.
    public double ReportAccuracy => Spec is null || Unit is null
        ? Precision
        : UnitUtils.ConvertFromInternalUnits(Precision, Unit);

    // A whole-number domain keeps the value on a whole number, so the search never asks Revit for
    // a fraction an integer parameter cannot hold.
    public double Normalize(double value)
    {
        double clamped = Math.Max(Floor, Math.Min(Cap, value));
        return IsWholeNumbers ? Math.Round(clamped, MidpointRounding.AwayFromZero) : clamped;
    }

    // The trace shows the value in the parameter's unit without its symbol.
    public string Format(double value) => Unit is null
        ? value.ToString("0.###", CultureInfo.CurrentCulture)
        : UnitUtils.ConvertFromInternalUnits(value, Unit).ToString("0.###", CultureInfo.CurrentCulture);

    // The probe map for the log: 'a..b' is a range, a value with '!' is one the probe rejected.
    public string DescribeRegions(IReadOnlyList<InvalidRegion> regions)
    {
        List<string> parts = new(regions.Count);
        foreach (InvalidRegion region in regions)
        {
            parts.Add(region switch
            {
                InvalidRegion.Point point => "point " + Format(point.Value),
                InvalidRegion.Range { Low: null, High: { } high } => "-inf.." + Format(high),
                InvalidRegion.Range { High: null, Low: { } low } => Format(low) + "..+inf",
                InvalidRegion.Range { Low: { } rangeLow, High: { } rangeHigh } =>
                    Format(rangeLow) + ".." + Format(rangeHigh),
                _ => string.Empty,
            });
        }

        return string.Join(";", parts);
    }

    private static ProbeDomain CreateWholeNumbers() => new(
        Cap: QuantityCap,
        Floor: 0,
        Step: WholeNumberStep,
        Precision: WholeNumberPrecision,
        Spec: null,
        Unit: null,
        IsWholeNumbers: true,
        SuppressZeroPoint: false);

    private static ProbeDomain CreatePlainQuantity() => new(
        Cap: QuantityCap,
        Floor: 0,
        Step: QuantityStep,
        Precision: QuantityPrecision,
        Spec: null,
        Unit: null,
        IsWholeNumbers: false,
        SuppressZeroPoint: false);

    private static ProbeDomain CreateMeasuredQuantity(ForgeTypeId spec, ForgeTypeId unit) => new(
        Cap: UnitUtils.ConvertToInternalUnits(QuantityCap, unit),
        Floor: 0,
        Step: UnitUtils.ConvertToInternalUnits(QuantityStep, unit),
        Precision: UnitUtils.ConvertToInternalUnits(QuantityPrecision, unit),
        Spec: spec,
        Unit: unit,
        IsWholeNumbers: false,
        SuppressZeroPoint: false);

    private static bool TryCreateLength(
        FamilyParameter parameter, ForgeTypeId spec, out ProbeDomain? domain)
    {
        domain = null;
        if (!TryReadUnit(parameter, out ForgeTypeId? unit)) return false;
        double cap = UnitUtils.ConvertToInternalUnits(LengthCapMeters, UnitTypeId.Meters);
        domain = new(
            Cap: cap,
            Floor: 0,
            Step: UnitUtils.ConvertToInternalUnits(LengthStepMillimeters, UnitTypeId.Millimeters),
            Precision: UnitUtils.ConvertToInternalUnits(LengthPrecisionMillimeters, UnitTypeId.Millimeters),
            Spec: spec,
            Unit: unit,
            IsWholeNumbers: false,
            SuppressZeroPoint: true);
        return true;
    }

    private static bool TryCreateAngle(
        FamilyParameter parameter, ForgeTypeId spec, out ProbeDomain? domain)
    {
        domain = null;
        if (!TryReadUnit(parameter, out ForgeTypeId? unit)) return false;
        double cap = UnitUtils.ConvertToInternalUnits(AngleCapDegrees, UnitTypeId.Degrees);
        domain = new(
            Cap: cap,
            Floor: -cap,
            Step: UnitUtils.ConvertToInternalUnits(AngleStepDegrees, UnitTypeId.Degrees),
            Precision: UnitUtils.ConvertToInternalUnits(AnglePrecisionDegrees, UnitTypeId.Degrees),
            Spec: spec,
            Unit: unit,
            IsWholeNumbers: false,
            SuppressZeroPoint: true);
        return true;
    }

    private static bool TryReadUnit(FamilyParameter parameter, out ForgeTypeId? unit)
    {
        unit = null;
        ForgeTypeId? candidate;
        try
        {
            candidate = parameter.GetUnitTypeId();
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException)
        {
            return false;
        }

        if (candidate is null || !UnitUtils.IsUnit(candidate)) return false;
        unit = candidate;
        return true;
    }

    private static ForgeTypeId? ReadSpec(FamilyParameter parameter)
    {
#if IS2021
        return parameter.Definition.GetSpecTypeId();
#else
        return parameter.Definition.GetDataType();
#endif
    }
}
