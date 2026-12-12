using System.Globalization;
using System.Windows.Data;

using Revit.Linter.Presentation.ViewModels;

namespace Revit.Linter.Presentation.Infrastructure;

/// <summary>Renders the relative age of a report row from its creation time and the view clock.</summary>
/// <remarks>
/// The table binds the created time and the view model's tick to this converter. Only realized cells
/// re-evaluate when the tick changes, so the periodic refresh no longer walks every row.
/// </remarks>
public sealed class ReportRowAgeMultiConverter : IMultiValueConverter
{
    /// <inheritdoc />
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] is not DateTime created || values[1] is not DateTime now)
            return string.Empty;

        return ReportRowAge.Format(created, now, culture);
    }

    /// <inheritdoc />
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
