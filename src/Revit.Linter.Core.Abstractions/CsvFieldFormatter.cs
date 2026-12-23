namespace Revit.Linter.Core.Abstractions;

/// <summary>Quotes and escapes fields according to the CSV rules.</summary>
public static class CsvFieldFormatter
{
    /// <summary>Determines whether a field must be wrapped in quotes.</summary>
    /// <param name="value">The field text.</param>
    /// <param name="delimiter">The field delimiter.</param>
    public static bool RequiresQuoting(string value, char delimiter) =>
        value.Contains(delimiter)
        || value.Contains('"')
        || value.Contains('\r')
        || value.Contains('\n');

    /// <summary>Wraps a field in quotes and doubles embedded quotes when required.</summary>
    /// <param name="value">The field text.</param>
    /// <param name="delimiter">The field delimiter.</param>
    public static string Format(string value, char delimiter) =>
        RequiresQuoting(value, delimiter)
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
}
