using Autodesk.Revit.DB;
using BenchmarkDotNet.Attributes;
using Nice3point.BenchmarkDotNet.Revit;

namespace Revit.Linter.Benchmark.Benchmarks;

/// <summary>
/// Benchmarks the per-length work of <c>TolerantLengthCheck.Check</c>.
/// </summary>
/// <remarks>
/// Production reads <c>Document.GetUnits().GetFormatOptions</c> and runs a LINQ chain over a fresh
/// <c>double[]</c> for every line element. The variants separate the cost of the document lookup from
/// the cost of the array and LINQ iterators.
/// </remarks>
public class TolerantLengthAllocationBenchmarks : RevitApiBenchmark
{
    private const int ElementCount = 1_000;
    private const double Tolerance = 0.5;
    private const int RoundingDigits = 7;
    private const double Epsilon = 1e-9;

    private Document _document = null!;
    private ForgeTypeId _unitTypeId = null!;
    private readonly double[] _coordinates = [100.0, 200.0, 0.0, 50.0, 50.0, 0.0];

    protected sealed override void OnGlobalSetup()
    {
        _document = Application.NewProjectDocument(UnitSystem.Metric);
        _unitTypeId = _document.GetUnits().GetFormatOptions(SpecTypeId.Length).GetUnitTypeId();
    }

    protected sealed override void OnGlobalCleanup()
    {
        _document.Close(false);
    }

    /// <summary>Mirrors the current production path: document lookup, array and LINQ per element.</summary>
    /// <returns>The number of tolerant elements; equal across variants.</returns>
    [Benchmark(Baseline = true)]
    public int Before_FormatOptionsLinqArray()
    {
        var tolerantCount = 0;
        for (var element = 0; element < ElementCount; element++)
        {
            FormatOptions formatOptions = _document.GetUnits().GetFormatOptions(SpecTypeId.Length);
            ForgeTypeId unitTypeId = formatOptions.GetUnitTypeId();
            double[] lengths =
            [
                _coordinates[0], _coordinates[1], _coordinates[2],
                _coordinates[3], _coordinates[4], _coordinates[5],
            ];
            bool tolerant = lengths
                .Select(length => UnitUtils.ConvertFromInternalUnits(length, unitTypeId))
                .Select(Math.Abs)
                .Select(length => Math.Round(length, RoundingDigits))
                .All(length => length % Tolerance <= Epsilon);
            if (tolerant)
                tolerantCount++;
        }

        return tolerantCount;
    }

    /// <summary>Keeps the array and LINQ chain, but reuses the unit format cached per document.</summary>
    /// <returns>The number of tolerant elements; equal across variants.</returns>
    [Benchmark]
    public int Middle_CachedUnitsLinqArray()
    {
        var tolerantCount = 0;
        for (var element = 0; element < ElementCount; element++)
        {
            double[] lengths =
            [
                _coordinates[0], _coordinates[1], _coordinates[2],
                _coordinates[3], _coordinates[4], _coordinates[5],
            ];
            bool tolerant = lengths
                .Select(length => UnitUtils.ConvertFromInternalUnits(length, _unitTypeId))
                .Select(Math.Abs)
                .Select(length => Math.Round(length, RoundingDigits))
                .All(length => length % Tolerance <= Epsilon);
            if (tolerant)
                tolerantCount++;
        }

        return tolerantCount;
    }

    /// <summary>Reuses the unit format and checks the values with a loop and no per-element array.</summary>
    /// <returns>The number of tolerant elements; equal across variants.</returns>
    [Benchmark]
    public int After_CachedUnitsLoop()
    {
        var tolerantCount = 0;
        for (var element = 0; element < ElementCount; element++)
        {
            var tolerant = true;
            for (var index = 0; index < _coordinates.Length; index++)
            {
                double length = Math.Round(
                    Math.Abs(UnitUtils.ConvertFromInternalUnits(_coordinates[index], _unitTypeId)),
                    RoundingDigits);
                if (length % Tolerance > Epsilon)
                {
                    tolerant = false;
                    break;
                }
            }

            if (tolerant)
                tolerantCount++;
        }

        return tolerantCount;
    }
}
