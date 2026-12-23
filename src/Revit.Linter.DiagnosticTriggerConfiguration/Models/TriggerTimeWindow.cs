using System.Globalization;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Models;

/// <summary>Represents a local time-of-day window made of one or more intervals.</summary>
/// <param name="Intervals">The intervals of the window.</param>
public sealed record TriggerTimeWindow(IReadOnlyList<TriggerTimeInterval> Intervals)
{
    /// <summary>Creates a window from its configured intervals.</summary>
    /// <param name="settings">The configured window, or <see langword="null"/>.</param>
    /// <returns>The parsed window, or <see langword="null"/> when the settings are invalid.</returns>
    public static TriggerTimeWindow? TryCreate(TriggerWindowSettings? settings)
    {
        if (settings is null || settings.Intervals.Count == 0) return null;

        List<TriggerTimeInterval> intervals = [];
        foreach (TriggerWindowInterval interval in settings.Intervals)
        {
            TimeSpan from = TimeSpan.Zero;
            if (!string.IsNullOrWhiteSpace(interval.From)
                && !TryParseTime(interval.From, out from, allowEndOfDay: false))
                return null;

            TimeSpan to = TimeSpan.FromDays(1);
            if (!string.IsNullOrWhiteSpace(interval.To)
                && !TryParseTime(interval.To, out to, allowEndOfDay: true))
                return null;
            if (to <= from) return null;
            intervals.Add(new TriggerTimeInterval(from, to));
        }

        return new TriggerTimeWindow(intervals);
    }

    /// <summary>Determines whether the local moment belongs to any interval of the window.</summary>
    /// <param name="moment">The local moment to test.</param>
    public bool Contains(DateTimeOffset moment)
    {
        TimeSpan local = moment.LocalDateTime.TimeOfDay;
        return Intervals.Any(interval => local >= interval.From && local < interval.To);
    }

    /// <summary>Parses a local time of day in the <c>HH:mm</c> form.</summary>
    /// <param name="text">The time text.</param>
    /// <param name="time">The parsed time when the text is valid.</param>
    /// <param name="allowEndOfDay">Whether <c>24:00</c> is accepted as the end of the day.</param>
    /// <returns><see langword="true"/> when the text is a valid time; otherwise, <see langword="false"/>.</returns>
    public static bool TryParseTime(string? text, out TimeSpan time, bool allowEndOfDay)
    {
        time = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string[] parts = text!.Trim().Split(':');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int hours)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minutes)
            || minutes is < 0 or > 59
            || hours < 0
            || hours > 24
            || (hours == 24 && (minutes != 0 || !allowEndOfDay)))
            return false;

        time = new TimeSpan(hours, minutes, 0);
        return true;
    }
}
