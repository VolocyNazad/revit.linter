using System.Globalization;

namespace Revit.Linter.DiagnosticTriggerConfiguration.Validation;

/// <summary>Parses the duration text used by trigger settings, for example <c>15m</c>.</summary>
public static class TriggerDuration
{
    /// <summary>Attempts to parse a positive duration with a unit suffix: <c>s</c>, <c>m</c>, <c>h</c> or <c>d</c>.</summary>
    /// <param name="text">The duration text.</param>
    /// <param name="duration">The parsed duration when the text is valid.</param>
    /// <returns><see langword="true"/> when the text is a valid positive duration; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse(string? text, out TimeSpan duration)
    {
        duration = default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string value = text!.Trim();
        char unit = char.ToLowerInvariant(value[value.Length - 1]);
        if (!int.TryParse(value.Substring(0, value.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int amount)
            || amount <= 0)
            return false;

        if (unit is not ('s' or 'm' or 'h' or 'd')) return false;

        duration = unit switch
        {
            's' => TimeSpan.FromSeconds(amount),
            'm' => TimeSpan.FromMinutes(amount),
            'h' => TimeSpan.FromHours(amount),
            _ => TimeSpan.FromDays(amount),
        };
        return true;
    }
}
