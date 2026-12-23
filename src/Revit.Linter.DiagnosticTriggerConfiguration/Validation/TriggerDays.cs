namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Parses the day names used by time-of-day triggers, for example <c>Mon</c>.</summary>
public static class TriggerDays
{
    /// <summary>Attempts to parse a list of day names; an empty list means every day.</summary>
    /// <param name="names">The day names.</param>
    /// <param name="days">The distinct days when every name is valid.</param>
    /// <returns><see langword="true"/> when every name is a valid day; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(IReadOnlyList<string>? names, out IReadOnlyList<DayOfWeek> days)
    {
        days = [];
        if (names is null || names.Count == 0)
        {
            days =
            [
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
                DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday,
            ];
            return true;
        }

        List<DayOfWeek> parsed = [];
        foreach (string name in names)
        {
            if (!TryParseDay(name, out DayOfWeek day)) return false;
            if (!parsed.Contains(day)) parsed.Add(day);
        }

        days = parsed;
        return true;
    }

    private static bool TryParseDay(string? name, out DayOfWeek day)
    {
        day = default;
        if (string.IsNullOrWhiteSpace(name)) return false;

        DayOfWeek? parsed = name!.Trim().ToLowerInvariant() switch
        {
            "mon" or "monday" => DayOfWeek.Monday,
            "tue" or "tuesday" => DayOfWeek.Tuesday,
            "wed" or "wednesday" => DayOfWeek.Wednesday,
            "thu" or "thursday" => DayOfWeek.Thursday,
            "fri" or "friday" => DayOfWeek.Friday,
            "sat" or "saturday" => DayOfWeek.Saturday,
            "sun" or "sunday" => DayOfWeek.Sunday,
            _ => null,
        };
        if (parsed is null) return false;

        day = parsed.Value;
        return true;
    }
}
