using Revit.Linter.DiagnosticTriggerConfiguration.Models;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Parses the time-of-day text used by time triggers, for example <c>18:00</c>.</summary>
public static class TriggerTimeOfDay
{
    /// <summary>Attempts to parse a local time of day in the <c>HH:mm</c> form.</summary>
    /// <param name="text">The time text.</param>
    /// <param name="timeOfDay">The parsed time of day when the text is valid.</param>
    /// <returns><see langword="true"/> when the text is a valid time of day; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? text, out TimeSpan timeOfDay) =>
        TriggerTimeWindow.TryParseTime(text, out timeOfDay, allowEndOfDay: false);
}
