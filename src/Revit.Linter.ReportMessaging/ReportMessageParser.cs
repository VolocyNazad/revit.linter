using System.Text;

namespace Revit.Linter.ReportMessaging;

/// <summary>
/// Parses named placeholders in report messages into rich text parts.
/// </summary>
public static class ReportMessageParser
{
    private const char OpenBrace = '{';
    private const char CloseBrace = '}';
    private const string ItemSeparator = ", ";
    private const string FoldedListPrefix = "+";
    private const string ListItemMarker = "\u2022 ";
    private const string LineBreakText = "\n";

    private static bool IsEscapedAt(string text, int index, char brace)
        => index + 1 < text.Length && text[index] == brace && text[index + 1] == brace;

    /// <summary>
    /// Replaces named placeholders with text or links while preserving escaped braces.
    /// </summary>
    /// <param name="text">The message template to parse.</param>
    /// <param name="args">The values keyed by placeholder name.</param>
    /// <param name="linkProvider">
    /// An optional function that converts a placeholder value into interactive links.
    /// </param>
    /// <returns>The ordered parts of the parsed message.</returns>
    public static IReadOnlyList<ReportTextPart> ParseTemplate(
        string text,
        IReadOnlyDictionary<string, object> args,
        Func<object?, IReadOnlyList<ReportLink>?>? linkProvider = null)
        => ParseTemplateCore(text, args, linkProvider, budget: null);

    /// <summary>
    /// Replaces named placeholders with text or links and folds every list value that exceeds
    /// <paramref name="budget"/> into its first items and an expander part.
    /// </summary>
    /// <remarks>
    /// Only a list value is folded: a list of elements rendered as links or a list of names rendered as
    /// text. Scalar text keeps its template form, so a long prose value such as a Revit warning
    /// description is not shortened. The expander carries the complete list, and the plain text built by
    /// <see cref="BuildPlainText"/> stays complete.
    /// </remarks>
    /// <param name="text">The message template to parse.</param>
    /// <param name="args">The values keyed by placeholder name.</param>
    /// <param name="linkProvider">
    /// An optional function that converts a placeholder value into interactive links.
    /// </param>
    /// <param name="budget">The limits applied to every list value.</param>
    /// <returns>The ordered display parts of the parsed message.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="budget"/> is <see langword="null"/>.</exception>
    public static IReadOnlyList<ReportTextPart> ParseTemplateForDisplay(
        string text,
        IReadOnlyDictionary<string, object> args,
        Func<object?, IReadOnlyList<ReportLink>?>? linkProvider,
        ReportDisplayBudget budget)
    {
        if (budget is null)
            throw new ArgumentNullException(nameof(budget));

        return ParseTemplateCore(text, args, linkProvider, budget);
    }

    private static IReadOnlyList<ReportTextPart> ParseTemplateCore(
        string text,
        IReadOnlyDictionary<string, object> args,
        Func<object?, IReadOnlyList<ReportLink>?>? linkProvider,
        ReportDisplayBudget? budget)
    {
        List<ReportTextPart> parts = [];
        StringBuilder? literal = null;
        int literalStart = 0;
        int index = 0;

        while (index < text.Length)
        {
            char current = text[index];

            if (current == OpenBrace)
            {
                if (IsEscapedAt(text, index, OpenBrace))
                {
                    AppendEscapedBrace(text, index, OpenBrace, ref literalStart, ref literal);
                    index += 2;
                    continue;
                }

                int endIndex = text.IndexOf(CloseBrace, index + 1);
                if (endIndex == -1)
                {
                    // An unclosed brace keeps the rest of the text verbatim; the final flush copies it.
                    break;
                }

                string key = text.Substring(index + 1, endIndex - index - 1);
                if (key.Length > 0 && args.TryGetValue(key, out object? value))
                {
                    FlushLiteral(parts, text, index, ref literalStart, ref literal);
                    AppendValueParts(parts, value, linkProvider, budget);
                    index = endIndex + 1;
                    literalStart = index;
                    continue;
                }

                // A missing or empty placeholder stays verbatim; skipping it lets the final flush
                // copy one contiguous range instead of allocating a temporary substring.
                index = endIndex + 1;
                continue;
            }

            if (IsEscapedAt(text, index, CloseBrace))
            {
                AppendEscapedBrace(text, index, CloseBrace, ref literalStart, ref literal);
                index += 2;
                continue;
            }

            index++;
        }

        FlushLiteral(parts, text, text.Length, ref literalStart, ref literal);
        return parts;
    }

    private static void AppendEscapedBrace(
        string text,
        int index,
        char brace,
        ref int literalStart,
        ref StringBuilder? literal)
    {
        literal ??= new StringBuilder();
        if (index > literalStart)
            literal.Append(text, literalStart, index - literalStart);
        literal.Append(brace);
        literalStart = index + 2;
    }

    private static void FlushLiteral(
        List<ReportTextPart> parts,
        string text,
        int endIndex,
        ref int literalStart,
        ref StringBuilder? literal)
    {
        if (literal is null)
        {
            if (endIndex > literalStart)
            {
                parts.Add(new ReportTextPart(
                    ReportInlineType.Text,
                    text.Substring(literalStart, endIndex - literalStart)));
            }
        }
        else
        {
            if (endIndex > literalStart)
                literal.Append(text, literalStart, endIndex - literalStart);
            if (literal.Length > 0)
                parts.Add(new ReportTextPart(ReportInlineType.Text, literal.ToString()));
            literal = null;
        }

        literalStart = endIndex;
    }

    /// <summary>
    /// Parses a message template and creates both rich and plain-text representations.
    /// </summary>
    /// <param name="text">The message template to parse.</param>
    /// <param name="args">The values keyed by placeholder name.</param>
    /// <param name="linkProvider">
    /// An optional function that converts a placeholder value into interactive links.
    /// </param>
    /// <returns>The parsed report message.</returns>
    public static ReportMessage Parse(
        string text,
        IReadOnlyDictionary<string, object> args,
        Func<object?, IReadOnlyList<ReportLink>?>? linkProvider = null)
    {
        IReadOnlyList<ReportTextPart> parts = ParseTemplate(text, args, linkProvider);
        return new(parts, BuildPlainText(parts));
    }

    private static void AppendValueParts(
        List<ReportTextPart> parts,
        object? value,
        Func<object?, IReadOnlyList<ReportLink>?>? linkProvider,
        ReportDisplayBudget? budget)
    {
        if (linkProvider?.Invoke(value) is { } links)
        {
            AppendListParts(
                parts,
                links,
                static link => new(ReportInlineType.Hyperlink, link.Text, link.Data),
                budget,
                namesAreQuoted: false);
            return;
        }

        if (value is string text)
        {
            parts.Add(new(ReportInlineType.Text, text));
            return;
        }

        if (value is IEnumerable<string> items)
        {
            AppendListParts(
                parts,
                items as IReadOnlyList<string> ?? items.ToArray(),
                static item => new(ReportInlineType.Text, item),
                budget,
                namesAreQuoted: true);
            return;
        }

        parts.Add(new(ReportInlineType.Text, value?.ToString() ?? string.Empty));
    }

    private static void AppendListParts<T>(
        List<ReportTextPart> parts,
        IReadOnlyList<T> items,
        Func<T, ReportTextPart> createPart,
        ReportDisplayBudget? budget,
        bool namesAreQuoted)
    {
        ReportDisplayBudget? quotes = namesAreQuoted ? budget : null;

        if (budget is null)
        {
            AppendInlineListParts(parts, items, createPart, items.Count, quotes);
            return;
        }

        int visibleCount = Math.Min(items.Count, Math.Max(0, budget.MaxInlineListItems));
        AppendInlineListParts(parts, items, createPart, visibleCount, quotes);
        if (visibleCount == items.Count)
            return;

        if (visibleCount > 0) parts.Add(new(ReportInlineType.Text, ItemSeparator));
        parts.Add(new(
            ReportInlineType.Expander,
            FoldedListPrefix + (items.Count - visibleCount),
            BuildExpandedListParts(items, createPart)));
    }

    // Inline form: the items share one line, so a comma separates them. A name is quoted because it is
    // free text and may itself contain a comma, while an identifier is a digit run and needs no quote.
    private static void AppendInlineListParts<T>(
        List<ReportTextPart> parts,
        IReadOnlyList<T> items,
        Func<T, ReportTextPart> createPart,
        int count,
        ReportDisplayBudget? quotes)
    {
        for (int index = 0; index < count; index++)
        {
            if (index > 0) parts.Add(new(ReportInlineType.Text, ItemSeparator));
            if (quotes is null)
            {
                parts.Add(createPart(items[index]));
                continue;
            }

            parts.Add(new(ReportInlineType.Text, quotes.ItemOpenQuote));
            parts.Add(createPart(items[index]));
            parts.Add(new(ReportInlineType.Text, quotes.ItemCloseQuote));
        }
    }

    // Expanded form: the revealed list lives in its own popup, so every item gets its own line and a
    // marker, which keeps even a name that contains the separator readable.
    private static List<ReportTextPart> BuildExpandedListParts<T>(
        IReadOnlyList<T> items,
        Func<T, ReportTextPart> createPart)
    {
        List<ReportTextPart> parts = new(items.Count == 0 ? 0 : items.Count * 3 - 1);
        for (int index = 0; index < items.Count; index++)
        {
            if (index > 0) parts.Add(new(ReportInlineType.LineBreak, LineBreakText));
            parts.Add(new(ReportInlineType.Text, ListItemMarker));
            parts.Add(createPart(items[index]));
        }
        return parts;
    }

    /// <summary>
    /// Concatenates report parts into a plain-text message.
    /// </summary>
    /// <param name="parts">The ordered message parts.</param>
    /// <returns>The concatenated message text.</returns>
    public static string BuildPlainText(IEnumerable<ReportTextPart> parts)
    {
        StringBuilder builder = new();
        foreach (var part in parts) builder.Append(part.Text);
        return builder.ToString();
    }
}
