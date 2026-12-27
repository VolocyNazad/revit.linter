using Revit.Linter.Presentation.ViewModels;
using System.Globalization;

namespace Revit.Linter.Presentation.Tests;

/// <summary>
/// Verifies that the age of a report row is measured against the moment it is rendered, which is what
/// lets an open report pane move the age forward instead of freezing it.
/// </summary>
public sealed class ReportRowAgeTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly DateTime Now = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Local);

    [Fact]
    public void Format_measures_the_row_against_the_given_moment()
    {
        Assert.Equal("2 minutes ago", FormatAgo(TimeSpan.FromMinutes(2), English));
        Assert.Equal("3 hours ago", FormatAgo(TimeSpan.FromHours(3), English));
    }

    [Fact]
    public void Format_states_a_row_that_just_appeared_as_now()
    {
        Assert.Equal("now", FormatAgo(TimeSpan.Zero, English));
        Assert.Equal("now", FormatAgo(TimeSpan.FromMilliseconds(500), English));
    }

    [Fact]
    public void Format_uses_english_units_and_singular_phrases()
    {
        Assert.Equal("one second ago", FormatAgo(TimeSpan.FromSeconds(1), English));
        Assert.Equal("2 seconds ago", FormatAgo(TimeSpan.FromSeconds(2), English));
        Assert.Equal("a minute ago", FormatAgo(TimeSpan.FromMinutes(1), English));
        Assert.Equal("an hour ago", FormatAgo(TimeSpan.FromHours(1), English));
        Assert.Equal("yesterday", FormatAgo(TimeSpan.FromDays(1), English));
        Assert.Equal("2 days ago", FormatAgo(TimeSpan.FromDays(2), English));
        Assert.Equal("one month ago", FormatAgo(TimeSpan.FromDays(30), English));
        Assert.Equal("2 months ago", FormatAgo(TimeSpan.FromDays(60), English));
        Assert.Equal("one year ago", FormatAgo(TimeSpan.FromDays(365), English));
        Assert.Equal("2 years ago", FormatAgo(TimeSpan.FromDays(730), English));
    }

    [Fact]
    public void Format_uses_russian_units_and_plural_forms()
    {
        Assert.Equal("сейчас", FormatAgo(TimeSpan.Zero, Russian));
        Assert.Equal("секунду назад", FormatAgo(TimeSpan.FromSeconds(1), Russian));
        Assert.Equal("2 секунды назад", FormatAgo(TimeSpan.FromSeconds(2), Russian));
        Assert.Equal("5 секунд назад", FormatAgo(TimeSpan.FromSeconds(5), Russian));
        Assert.Equal("минуту назад", FormatAgo(TimeSpan.FromMinutes(1), Russian));
        Assert.Equal("2 минуты назад", FormatAgo(TimeSpan.FromMinutes(2), Russian));
        Assert.Equal("5 минут назад", FormatAgo(TimeSpan.FromMinutes(5), Russian));
        Assert.Equal("час назад", FormatAgo(TimeSpan.FromHours(1), Russian));
        Assert.Equal("3 часа назад", FormatAgo(TimeSpan.FromHours(3), Russian));
        Assert.Equal("вчера", FormatAgo(TimeSpan.FromDays(1), Russian));
        Assert.Equal("2 дня назад", FormatAgo(TimeSpan.FromDays(2), Russian));
        Assert.Equal("месяц назад", FormatAgo(TimeSpan.FromDays(30), Russian));
        Assert.Equal("2 месяца назад", FormatAgo(TimeSpan.FromDays(60), Russian));
        Assert.Equal("год назад", FormatAgo(TimeSpan.FromDays(365), Russian));
        Assert.Equal("2 года назад", FormatAgo(TimeSpan.FromDays(730), Russian));
    }

    [Fact]
    public void Format_describes_a_future_moment()
    {
        Assert.Equal("a minute from now", FormatAhead(TimeSpan.FromMinutes(1), English));
        Assert.Equal("2 hours from now", FormatAhead(TimeSpan.FromHours(2), English));
        Assert.Equal("tomorrow", FormatAhead(TimeSpan.FromDays(1), English));
        Assert.Equal("через минуту", FormatAhead(TimeSpan.FromMinutes(1), Russian));
        Assert.Equal("через 2 часа", FormatAhead(TimeSpan.FromHours(2), Russian));
        Assert.Equal("завтра", FormatAhead(TimeSpan.FromDays(1), Russian));
    }

    [Fact]
    public void Format_uses_the_requested_culture_and_restores_the_thread_cultures()
    {
        CultureInfo previousCulture = CultureInfo.CurrentCulture;
        CultureInfo previousUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = English;
            CultureInfo.CurrentUICulture = English;

            Assert.Equal("2 минуты назад", FormatAgo(TimeSpan.FromMinutes(2), Russian));
            Assert.Equal(English, CultureInfo.CurrentCulture);
            Assert.Equal(English, CultureInfo.CurrentUICulture);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUiCulture;
        }
    }

    private static string FormatAgo(TimeSpan elapsed, CultureInfo culture) =>
        ReportRowAge.Format(Now - elapsed, Now, culture);

    private static string FormatAhead(TimeSpan elapsed, CultureInfo culture) =>
        ReportRowAge.Format(Now + elapsed, Now, culture);
}
