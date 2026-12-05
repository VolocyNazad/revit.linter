using System.Text;

namespace Revit.Linter.SizeTableDiagnostics.Diagnostics.SizeTables;

/// <summary>Finds the size lookup calls in a family formula.</summary>
internal static class SizeLookupFormulaParser
{
    private const string FunctionName = "size_lookup";

    /// <summary>Parses every <c>size_lookup</c> call in a formula, including nested calls.</summary>
    /// <param name="formula">The formula text, or <see langword="null"/> when the parameter has none.</param>
    /// <param name="formulaParameterName">The parameter that owns the formula.</param>
    /// <returns>The calls in the order they appear.</returns>
    public static IReadOnlyList<SizeLookupCall> Parse(string? formula, string formulaParameterName)
    {
        // Explicit null check: string.IsNullOrWhiteSpace carries no NotNullWhen contract on net48.
        if (formula is null || string.IsNullOrWhiteSpace(formula)) return [];

        List<SizeLookupCall> calls = [];
        int searchFrom = 0;
        while (TryFindFunction(formula, searchFrom, out int openParenthesis))
        {
            if (TryFindClosingParenthesis(formula, openParenthesis, out int closeParenthesis))
            {
                string arguments = formula.Substring(
                    openParenthesis + 1, closeParenthesis - openParenthesis - 1);
                AddCall(calls, arguments, formulaParameterName);
            }
            searchFrom = openParenthesis + 1;
        }
        return calls;
    }

    private static void AddCall(List<SizeLookupCall> calls, string arguments, string formulaParameterName)
    {
        IReadOnlyList<string> parts = SplitTopLevel(arguments);
        if (parts.Count < 2) return;

        SizeLookupArgument table = ParseArgument(parts[0]);
        SizeLookupArgument column = ParseArgument(parts[1]);
        // Both arguments can be expressions; the call is kept so DOC007 can report that
        // neither the table nor the column name can be determined.
        calls.Add(new SizeLookupCall(formulaParameterName, table, column));
    }

    private static bool TryFindFunction(string text, int searchFrom, out int openParenthesis)
    {
        FormulaScanner scanner = new(text, searchFrom);
        while (scanner.TryRead(out int index, out _))
        {
            if (!MatchesFunctionName(text, index)) continue;

            int next = index + FunctionName.Length;
            while (next < text.Length && char.IsWhiteSpace(text[next])) next++;
            if (next >= text.Length || text[next] != '(') continue;

            openParenthesis = next;
            return true;
        }
        openParenthesis = -1;
        return false;
    }

    private static bool MatchesFunctionName(string text, int index)
    {
        if (index + FunctionName.Length > text.Length) return false;
        if (index > 0 && IsIdentifierPart(text[index - 1])) return false;
        return string.Compare(
            text, index, FunctionName, 0, FunctionName.Length, StringComparison.OrdinalIgnoreCase) == 0;
    }

    private static bool TryFindClosingParenthesis(string text, int openParenthesis, out int closeParenthesis)
    {
        int depth = 1;
        FormulaScanner scanner = new(text, openParenthesis + 1);
        while (scanner.TryRead(out int index, out char current))
        {
            if (current == '(')
            {
                depth++;
                continue;
            }
            if (current != ')') continue;

            depth--;
            if (depth != 0) continue;

            closeParenthesis = index;
            return true;
        }
        closeParenthesis = -1;
        return false;
    }

    private static IReadOnlyList<string> SplitTopLevel(string text)
    {
        List<string> parts = [];
        int depth = 0;
        int start = 0;
        FormulaScanner scanner = new(text, 0);
        while (scanner.TryRead(out int index, out char current))
        {
            if (current == '(')
            {
                depth++;
                continue;
            }
            if (current == ')')
            {
                if (depth > 0) depth--;
                continue;
            }
            if (current != ',' || depth != 0) continue;

            parts.Add(text.Substring(start, index - start));
            start = index + 1;
        }
        parts.Add(text.Substring(start));
        return parts;
    }

    private static SizeLookupArgument ParseArgument(string text)
    {
        // Only a quoted value or a single parameter is resolved statically. An expression such
        // as IF(...) or a text concatenation stays unresolved; DOC007 reports it, and the table
        // checks leave it to manual review.
        string value = text.Trim();
        if (value.Length == 0) return SizeLookupArgument.Unresolved;

        if (value[0] == '"')
        {
            return TryParseStringLiteral(value, out string literal)
                ? new SizeLookupArgument(literal, null)
                : SizeLookupArgument.Unresolved;
        }

        if (value[0] == '[' && value[value.Length - 1] == ']' && value.Length > 2)
        {
            string parameterName = value.Substring(1, value.Length - 2);
            return parameterName.IndexOf(']') >= 0
                ? SizeLookupArgument.Unresolved
                : new SizeLookupArgument(null, parameterName);
        }

        return IsIdentifier(value)
            ? new SizeLookupArgument(null, value)
            : SizeLookupArgument.Unresolved;
    }

    private static bool IsIdentifier(string value)
    {
        if (value.Length == 0) return false;
        if (!char.IsLetter(value[0]) && value[0] != '_') return false;
        for (int index = 1; index < value.Length; index++)
        {
            if (!IsIdentifierPart(value[index])) return false;
        }
        return true;
    }

    private static bool IsIdentifierPart(char value) => char.IsLetterOrDigit(value) || value == '_';

    private static bool TryParseStringLiteral(string value, out string literal)
    {
        literal = string.Empty;
        if (value.Length < 2 || value[0] != '"') return false;

        StringBuilder builder = new(value.Length);
        int index = 1;
        while (index < value.Length)
        {
            char current = value[index];
            if (current != '"')
            {
                builder.Append(current);
                index++;
                continue;
            }
            if (index + 1 < value.Length && value[index + 1] == '"')
            {
                builder.Append('"');
                index += 2;
                continue;
            }
            if (index != value.Length - 1) return false;

            literal = builder.ToString();
            return true;
        }
        return false;
    }

    /// <summary>Reads the formula outside string literals and bracketed parameter names.</summary>
    private struct FormulaScanner
    {
        private readonly string _text;
        private int _index;
        private bool _inString;
        private bool _inBracket;

        public FormulaScanner(string text, int index)
        {
            _text = text;
            _index = index;
        }

        /// <summary>Returns the next character that is not inside a string or brackets.</summary>
        /// <param name="index">The position of the returned character.</param>
        /// <param name="current">The character at <paramref name="index"/>.</param>
        /// <returns><see langword="true"/> when a character was read; otherwise the text is exhausted.</returns>
        public bool TryRead(out int index, out char current)
        {
            while (_index < _text.Length)
            {
                char value = _text[_index];
                if (_inString)
                {
                    if (value != '"')
                    {
                        _index++;
                        continue;
                    }
                    if (_index + 1 < _text.Length && _text[_index + 1] == '"')
                    {
                        _index += 2;
                        continue;
                    }
                    _inString = false;
                    _index++;
                    continue;
                }
                if (_inBracket)
                {
                    if (value == ']') _inBracket = false;
                    _index++;
                    continue;
                }
                if (value == '"')
                {
                    _inString = true;
                    _index++;
                    continue;
                }
                if (value == '[')
                {
                    _inBracket = true;
                    _index++;
                    continue;
                }

                index = _index;
                current = value;
                _index++;
                return true;
            }

            index = -1;
            current = '\0';
            return false;
        }
    }
}
