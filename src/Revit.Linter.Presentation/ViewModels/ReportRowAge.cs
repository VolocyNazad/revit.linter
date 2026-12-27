using System.Globalization;

namespace Revit.Linter.Presentation.ViewModels;

/// <summary>
/// Renders how long ago a report row was created as relative text.
/// </summary>
/// <remarks>
/// The age is measured against a caller-supplied moment rather than against the clock inside the
/// formatter, so a row can be re-rendered as time passes and the rendering itself stays testable.
/// </remarks>
public static class ReportRowAge
{
    /// <summary>Gets the age of a row created at the given local time, as seen at the given local time.</summary>
    /// <param name="created">The local time the row was created.</param>
    /// <param name="now">The local time the age is measured against.</param>
    /// <param name="culture">The culture the text is written in.</param>
    /// <returns>The localized distance of time in words, for example <c>2 minutes ago</c>.</returns>
    public static string Format(DateTime created, DateTime now, CultureInfo culture)
    {
        CultureInfo previousCulture = CultureInfo.CurrentCulture;
        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            return FormatCore(created, now, culture);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousUiCulture;
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    private static string FormatCore(DateTime created, DateTime now, CultureInfo culture)
    {
        // The row stores local wall-clock time, so the comparison stays in the same frame and does not
        // move it between time zones.
        TimeSpan elapsed = now - created;
        bool future = elapsed < TimeSpan.Zero;
        TimeSpan span = future ? -elapsed : elapsed;
        if (span.TotalSeconds < 1) return ReportRowAgeLocalizations.Now;

        if (span.TotalMinutes < 1)
            return Format(span.TotalSeconds, Unit.Seconds, future, culture);
        if (span.TotalHours < 1)
            return Format(span.TotalMinutes, Unit.Minutes, future, culture);
        if (span.TotalDays < 1)
            return Format(span.TotalHours, Unit.Hours, future, culture);
        if (span.TotalDays < 2)
            return future ? ReportRowAgeLocalizations.Tomorrow : ReportRowAgeLocalizations.Yesterday;
        if (span.TotalDays < 30)
            return Format(span.TotalDays, Unit.Days, future, culture);
        if (span.TotalDays < 345)
            return Format(span.TotalDays / 30, Unit.Months, future, culture);
        return Format(span.TotalDays / 365, Unit.Years, future, culture);
    }

    private static string Format(double amount, Unit unit, bool future, CultureInfo culture)
    {
        int value = Math.Max(1, (int)amount);
        if (value == 1)
        {
            string singular = Singular(unit, future);
            if (singular.Length > 0) return singular;
        }

        string label = Plural(value, culture, unit);
        return future
            ? ReportRowAgeLocalizations.FormatFromNow(value, label)
            : ReportRowAgeLocalizations.FormatAgo(value, label);
    }

    private static string Singular(Unit unit, bool future) => (unit, future) switch
    {
        (Unit.Seconds, false) => ReportRowAgeLocalizations.SecondsAgoOne,
        (Unit.Minutes, false) => ReportRowAgeLocalizations.MinutesAgoOne,
        (Unit.Hours, false) => ReportRowAgeLocalizations.HoursAgoOne,
        (Unit.Months, false) => ReportRowAgeLocalizations.MonthsAgoOne,
        (Unit.Years, false) => ReportRowAgeLocalizations.YearsAgoOne,
        (Unit.Seconds, true) => ReportRowAgeLocalizations.SecondsFromNowOne,
        (Unit.Minutes, true) => ReportRowAgeLocalizations.MinutesFromNowOne,
        (Unit.Hours, true) => ReportRowAgeLocalizations.HoursFromNowOne,
        (Unit.Months, true) => ReportRowAgeLocalizations.MonthsFromNowOne,
        (Unit.Years, true) => ReportRowAgeLocalizations.YearsFromNowOne,
        _ => string.Empty,
    };

    private static string Plural(int value, CultureInfo culture, Unit unit)
    {
        bool russian = string.Equals(culture.TwoLetterISOLanguageName, "ru", StringComparison.OrdinalIgnoreCase);
        int lastDigit = value % 10;
        int lastTwoDigits = value % 100;
        if (russian && lastDigit == 1 && lastTwoDigits != 11)
            return UnitLabel(unit, Form.One);
        if (russian && lastDigit >= 2 && lastDigit <= 4 && (lastTwoDigits < 12 || lastTwoDigits > 14))
            return UnitLabel(unit, Form.Few);
        if (value == 1)
            return UnitLabel(unit, Form.One);
        return UnitLabel(unit, Form.Many);
    }

    private static string UnitLabel(Unit unit, Form form) => unit switch
    {
        Unit.Seconds => form switch
        {
            Form.One => ReportRowAgeLocalizations.SecondsOne,
            Form.Few => ReportRowAgeLocalizations.SecondsFew,
            _ => ReportRowAgeLocalizations.SecondsMany,
        },
        Unit.Minutes => form switch
        {
            Form.One => ReportRowAgeLocalizations.MinutesOne,
            Form.Few => ReportRowAgeLocalizations.MinutesFew,
            _ => ReportRowAgeLocalizations.MinutesMany,
        },
        Unit.Hours => form switch
        {
            Form.One => ReportRowAgeLocalizations.HoursOne,
            Form.Few => ReportRowAgeLocalizations.HoursFew,
            _ => ReportRowAgeLocalizations.HoursMany,
        },
        Unit.Days => form switch
        {
            Form.One => ReportRowAgeLocalizations.DaysOne,
            Form.Few => ReportRowAgeLocalizations.DaysFew,
            _ => ReportRowAgeLocalizations.DaysMany,
        },
        Unit.Months => form switch
        {
            Form.One => ReportRowAgeLocalizations.MonthsOne,
            Form.Few => ReportRowAgeLocalizations.MonthsFew,
            _ => ReportRowAgeLocalizations.MonthsMany,
        },
        _ => form switch
        {
            Form.One => ReportRowAgeLocalizations.YearsOne,
            Form.Few => ReportRowAgeLocalizations.YearsFew,
            _ => ReportRowAgeLocalizations.YearsMany,
        },
    };

    private enum Unit
    {
        Seconds,
        Minutes,
        Hours,
        Days,
        Months,
        Years,
    }

    private enum Form
    {
        One,
        Few,
        Many,
    }
}
