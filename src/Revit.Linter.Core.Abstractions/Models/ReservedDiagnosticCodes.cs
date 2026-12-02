namespace Revit.Linter.Core.Abstractions.Models;

/// <summary>Names the diagnostic codes the product reserves for its own configured rules.</summary>
/// <remarks>
/// The practical tour owns its training check as a rule in the managed tour file. A rule from any other
/// configuration file may not use the reserved prefix, so neither a user rule nor a built-in check can
/// shadow the training check and take over its lifecycle, task steps or new-check offer.
/// </remarks>
public static class ReservedDiagnosticCodes
{
    /// <summary>The code prefix reserved for the managed practical-tour file.</summary>
    public const string TourPrefix = "TOUR";

    /// <summary>The code of the managed practical-tour training check.</summary>
    public const string TourCheck = TourPrefix + "001";

    /// <summary>Returns whether the code starts with a reserved prefix.</summary>
    /// <param name="code">The diagnostic code.</param>
    /// <returns>
    /// <see langword="true"/> when the leading letters of the code spell a reserved prefix;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>The comparison ignores case, so a differently cased prefix cannot bypass the reservation.</remarks>
    public static bool HasReservedPrefix(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return false;

        string value = code!;
        int length = 0;
        while (length < value.Length && char.IsLetter(value[length])) length++;
        if (length == 0) return false;

        return string.Equals(
            value.Substring(0, length), TourPrefix, StringComparison.OrdinalIgnoreCase);
    }
}
