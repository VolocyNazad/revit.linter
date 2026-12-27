namespace Revit.Linter.FragileFamilyParametersDiagnostics.Diagnostics.FragileFamilyParameters;

// An invalid run of the parameter. A Range breaks between Low and High, and a null end means the run
// continues to the tested cap. A run narrower than twice the reporting precision is one Point.
internal abstract record InvalidRegion(string Message)
{
    private const double ZeroTolerance = 1e-9;

    // A value exactly at zero is broken zero-size geometry rather than a fragile range, so a point
    // at zero is not reported.
    public static bool IsZeroPoint(double value) => Math.Abs(value) < ZeroTolerance;

    public sealed record Range(double? Low, double? High, string Message) : InvalidRegion(Message);

    public sealed record Point(double Value, string Message) : InvalidRegion(Message);
}
