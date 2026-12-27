using System.Globalization;

namespace Revit.Linter.Languages.Languages;

internal static class StringFormulaText
{
    public static string ToTitleCase(string value) =>
        string.IsNullOrEmpty(value) ? value : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(value);

    public static string ToSentenceCase(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;

        char[] characters = value.ToCharArray();
        for (int index = 0; index < characters.Length; index++)
        {
            if (!char.IsLetter(characters[index])) continue;
            characters[index] = char.ToUpper(characters[index], CultureInfo.CurrentCulture);
            return new string(characters);
        }

        return value;
    }
}
