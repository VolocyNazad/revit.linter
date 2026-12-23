namespace Revit.Linter.Core.Abstractions;

/// <summary>Replaces characters that are not valid in file names.</summary>
public static class FileNameSanitizer
{
    /// <summary>Returns the text with invalid file-name characters replaced.</summary>
    /// <param name="value">The text to sanitize.</param>
    /// <param name="replacement">The character used for an invalid character.</param>
    public static string Sanitize(string value, char replacement = '_')
    {
        char[] invalidCharacters = Path.GetInvalidFileNameChars();
        return string.Concat(value.Select(character =>
            invalidCharacters.Contains(character) ? replacement : character));
    }
}
