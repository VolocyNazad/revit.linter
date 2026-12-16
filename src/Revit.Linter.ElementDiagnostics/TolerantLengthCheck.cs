using Revit.Linter.DocumentQueries.Abstractions.Services;

namespace Revit.Linter.ElementDiagnostics;

/// <summary>Checks whether model lengths sit on a whole or half unit in the document units.</summary>
internal static class TolerantLengthCheck
{
    private const double Tolerance = 0.5;
    private const int RoundingDigits = 7;
    private const double Epsilon = 1e-9;

    /// <summary>Returns whether every given length is a whole or half document unit.</summary>
    /// <param name="document">The document that supplies the length format.</param>
    /// <param name="documentQueries">The per-run query cache, or <see langword="null"/> outside a run.</param>
    /// <param name="first">The first length in Revit internal units.</param>
    /// <param name="second">The second length in Revit internal units.</param>
    /// <param name="third">The third length in Revit internal units.</param>
    public static bool Check(
        Document document,
        IDocumentQueryService? documentQueries,
        double first,
        double second,
        double third)
    {
        ForgeTypeId unitTypeId = DocumentGeometryQueries.GetLengthUnitTypeId(document, documentQueries);
        return
            IsTolerant(first, unitTypeId) &&
            IsTolerant(second, unitTypeId) &&
            IsTolerant(third, unitTypeId);
    }

    /// <summary>Returns whether every given length is a whole or half document unit.</summary>
    /// <param name="document">The document that supplies the length format.</param>
    /// <param name="documentQueries">The per-run query cache, or <see langword="null"/> outside a run.</param>
    /// <param name="first">The first length in Revit internal units.</param>
    /// <param name="second">The second length in Revit internal units.</param>
    /// <param name="third">The third length in Revit internal units.</param>
    /// <param name="fourth">The fourth length in Revit internal units.</param>
    /// <param name="fifth">The fifth length in Revit internal units.</param>
    /// <param name="sixth">The sixth length in Revit internal units.</param>
    public static bool Check(
        Document document,
        IDocumentQueryService? documentQueries,
        double first,
        double second,
        double third,
        double fourth,
        double fifth,
        double sixth)
    {
        ForgeTypeId unitTypeId = DocumentGeometryQueries.GetLengthUnitTypeId(document, documentQueries);
        return
            IsTolerant(first, unitTypeId) &&
            IsTolerant(second, unitTypeId) &&
            IsTolerant(third, unitTypeId) &&
            IsTolerant(fourth, unitTypeId) &&
            IsTolerant(fifth, unitTypeId) &&
            IsTolerant(sixth, unitTypeId);
    }

    /// <summary>Returns whether one length is a whole or half document unit.</summary>
    /// <param name="internalValue">The length in Revit internal units.</param>
    /// <param name="unitTypeId">The document length unit already resolved for this element.</param>
    public static bool IsTolerant(double internalValue, ForgeTypeId unitTypeId)
    {
        double length = UnitUtils.ConvertFromInternalUnits(internalValue, unitTypeId);
        return Math.Round(Math.Abs(length), RoundingDigits) % Tolerance <= Epsilon;
    }
}
